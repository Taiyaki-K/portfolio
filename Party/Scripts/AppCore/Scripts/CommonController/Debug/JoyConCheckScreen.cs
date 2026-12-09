using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

using R3;
using UnityJoyCon;

namespace Party.AppCore
{
    /// <summary>
    /// 【運営用】Joy-Conの通信チェック画面。タイトル画面でF2キーを押すと <see cref="TitlePanel"/> が作り、
    /// もう一度F2を押すかタイトルを離れると破棄する。常駐しないので、開いていない間(プレイ中を含む)は何も動かない。
    /// 受信したデータは読むだけで、入力の処理には手を加えない。配布用のビルドでも使える。
    /// 調べることは2つ。
    /// 1. 通信の安定度: Joy-Conごとの、1秒に届く回数・届かなかった時間と回数・電池の残量。
    /// 2. 遅れの差: 2台のボタン同士を突き合わせて同時に押し、届いた時刻の差を平均する(画面には #1 と比べた結果を並べる)。
    /// 時刻には <c>InputEventPtr.time</c>(受信したイベントの時刻)を使う。
    /// </summary>
    public sealed class JoyConCheckScreen : MonoBehaviour
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>通信の安定度の判定。</summary>
        private enum LinkQuality
        {
            Measuring,
            Good,
            Caution,
            Unstable,
            NoSignal,
            Disconnected,
        }

        /// <summary>1台のJoy-Conの受信の記録。</summary>
        private sealed class DeviceRecord
        {
            // ==========================================
            // フィールド (Fields)
            // ==========================================
            private readonly SwitchJoyConHID _device;
            private readonly int _number;
            private readonly double _startTime;

            // 直近の受信の時刻と、その1つ前の受信から空いた時間。GapWindowSeconds より古いものは捨てる。
            private readonly Queue<(double Time, double Gap)> _reports = new();

            private double _lastReportTime;
            private double _lastPressTime = double.NegativeInfinity;
            private uint _previousButtons;
            private bool _hasReport;
            private int _dropoutCount;
            private int _batteryLevel;
            private bool _isCharging;

            // ==========================================
            // プロパティ (Properties)
            // ==========================================
            public SwitchJoyConHID Device => _device;
            public int Number => _number;
            public bool HasReport => _hasReport;
            public double LastPressTime => _lastPressTime;
            public int DropoutCount => _dropoutCount;
            public int BatteryLevel => _batteryLevel;
            public bool IsCharging => _isCharging;

            // ==========================================
            // メソッド (Methods)
            // ==========================================
            public DeviceRecord(SwitchJoyConHID device, int number, double now)
            {
                _device = device;
                _number = number;
                _startTime = now;
            }

            /// <summary>受信を1回記録する。1つ前の受信から新しく押されたボタンがあれば true。</summary>
            public bool AddReport(double time, uint buttons, int batteryLevel, bool isCharging)
            {
                double gap = _hasReport ? time - _lastReportTime : 0d;
                if (gap >= DropoutSeconds) _dropoutCount++;

                bool isNewPress = _hasReport && (buttons & ~_previousButtons) != 0;
                if (isNewPress) _lastPressTime = time;

                _reports.Enqueue((time, gap));
                _lastReportTime = time;
                _previousButtons = buttons;
                _batteryLevel = batteryLevel;
                _isCharging = isCharging;
                _hasReport = true;
                return isNewPress;
            }

            /// <summary>古くなった受信の記録を捨てる。</summary>
            public void Prune(double now)
            {
                while (_reports.Count > 0 && _reports.Peek().Time < now - GapWindowSeconds)
                {
                    _reports.Dequeue();
                }
            }

            public double GetElapsedSeconds(double now)
            {
                return now - _startTime;
            }

            /// <summary>最後に届いてから(まだ一度も届いていなければ、測り始めてから)の時間。</summary>
            public double GetSilentSeconds(double now)
            {
                return now - (_hasReport ? _lastReportTime : _startTime);
            }

            public double GetReportsPerSecond(double now)
            {
                double windowSeconds = Math.Min(RateWindowSeconds, now - _startTime);
                if (windowSeconds <= 0d) return 0d;

                int count = 0;
                foreach ((double Time, double Gap) report in _reports)
                {
                    if (report.Time >= now - windowSeconds) count++;
                }

                return count / windowSeconds;
            }

            /// <summary>直近の記録の中で、いちばん長く届かなかった時間。いま途切れている最中なら、その長さも含める。</summary>
            public double GetLongestGapSeconds(double now)
            {
                double silentSeconds = GetSilentSeconds(now);
                double longest = silentSeconds >= DropoutSeconds ? silentSeconds : 0d;

                foreach ((double Time, double Gap) report in _reports)
                {
                    longest = Math.Max(longest, report.Gap);
                }

                return longest;
            }
        }

        /// <summary>2台の組で測った差の合計と回数。差は「番号の大きい方の時刻 - 小さい方の時刻」(正なら、大きい方が遅い)。</summary>
        private sealed class PairRecord
        {
            // ==========================================
            // フィールド (Fields)
            // ==========================================
            private double _totalSeconds;
            private int _count;

            // ==========================================
            // プロパティ (Properties)
            // ==========================================
            public int Count => _count;
            public double AverageSeconds => _count > 0 ? _totalSeconds / _count : 0d;

            // ==========================================
            // メソッド (Methods)
            // ==========================================
            public void Add(double differenceSeconds)
            {
                _totalSeconds += differenceSeconds;
                _count++;
            }
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        // 安定度の判定の線引き。仮の目安なので、実機の数字を見て調整する。
        private const double DropoutSeconds = 0.05d;
        private const double UnstableGapSeconds = 0.1d;
        private const double CautionReportsPerSecond = 50d;
        private const double UnstableReportsPerSecond = 40d;
        private const double NoSignalSeconds = 1d;
        private const double MinMeasureSeconds = 2d;
        private const double RateWindowSeconds = 3d;
        private const double GapWindowSeconds = 10d;

        // 同時押しの比較。この時間内に別の2台が押されたら、同時押しの1回と数える。
        private const double PairWindowSeconds = 0.2d;
        // 1回数えたあと、同じ突き当てで押されたほかのボタンを数えないための待ち時間。
        private const double PairCooldownSeconds = 0.3d;
        private const int MinCompareDeviceCount = 2;
        private const int RequiredPairCount = 20;
        private const double NegligibleDifferenceSeconds = 0.01d;

        // Joy-Conの番号は1から。#1 を遅れの比較の基準にする。
        private const int ReferenceNumber = 1;
        private const double PressHighlightSeconds = 0.3d;
        private const double MillisecondsPerSecond = 1000d;

        private const string TitleText = "Joy-Con 通信チェック　　F2キー：閉じる　　Rキー：記録を消して測り直す";
        private const string StabilityHeadingText = "① 通信の安定度（置いておくだけで測れます）";
        private const string DelayHeadingText = "② 遅れの差（2台を同時に押して、#1 と比べます）";
        private const string HintHeadingText = "結果が悪いときは";
        private const string NoDeviceText = "Joy-Con が見つかりません。PCとペアリングされているか確認してください。";
        private const string NeedTwoDevicesText = "比べるには、Joy-Con が2台以上必要です。";
        private const string NoLastPairText = "直近の1回：まだありません";
        private const string NoValueText = "－";

        private const float ReferenceScreenHeight = 1080f;
        private const float Half = 0.5f;
        private const float PanelWidth = 1500f;
        private const float Padding = 32f;
        private const float ContentWidth = PanelWidth - Padding * 2f;
        private const float TitleHeight = 52f;
        private const float HeadingHeight = 44f;
        private const float RowHeight = 40f;
        private const float NoteHeight = 34f;
        private const float SectionGap = 18f;
        private const int SectionCount = 3;
        private const int TitleFontSize = 32;
        private const int HeadingFontSize = 28;
        private const int RowFontSize = 24;
        private const int NoteFontSize = 21;
        private const int FrontGuiDepth = -900;

        private static readonly string[] ColumnTitles = { "Joy-Con", "1秒に届く回数", "直近10秒の最長途切れ", "途切れた回数", "電池", "判定" };
        private static readonly float[] ColumnWidths = { 280f, 210f, 260f, 220f, 260f, 200f };

        private static readonly string[] StabilityNotes =
        {
            "ボタンを押すと、そのJoy-Conの行が黄色くなります（どれがどれか確かめられます）。",
            "途切れ＝0.05秒（50ミリ秒）以上データが届かないこと。判定の線引きは仮の目安です。",
        };

        private static readonly string[] DelayInstructions =
        {
            "1. #1 と、比べたい1台を両手に持ち、ボタン同士を向かい合わせて、素早くカチッと押し当てます。",
            "2. スティックがぶつからないボタン（ZR・ZLなど）がおすすめです。1台につき20回くり返します。",
            "3. 測っている間、ほかの人はボタンを押さないでください。",
        };

        private static readonly string[] Hints =
        {
            "・1台だけ悪い → 持つ場所を入れ替える。悪さがJoy-Conについてくるなら、ペアリングし直すか予備に交換する。",
            "・全部いっしょに悪い → PCのWi-Fiを切る。USB 3.0の機器をPCから離す。",
            "※ ボタンを押してから画面に出るまでの時間そのものは、この画面では測れません。",
        };

        // 電池の残量の段階(0〜SwitchJoyConReportReader.MaxBatteryLevel)の呼び方。
        private static readonly string[] BatteryLabels = { "空", "残りわずか", "少ない", "ふつう", "十分" };

        private static readonly Color PanelColor = new(0.08f, 0.08f, 0.12f, 0.97f);
        private static readonly Color HighlightColor = new(1f, 0.85f, 0.2f, 0.35f);
        private static readonly Color HeadingColor = new(1f, 0.88f, 0.45f);
        private static readonly Color NoteColor = new(0.78f, 0.8f, 0.86f);
        private static readonly Color GoodColor = new(0.45f, 0.95f, 0.55f);
        private static readonly Color CautionColor = new(1f, 0.85f, 0.3f);
        private static readonly Color BadColor = new(1f, 0.45f, 0.4f);

        private readonly List<DeviceRecord> _records = new();
        private readonly Dictionary<(int Lower, int Higher), PairRecord> _pairs = new();

        // 同時押しの1台目(2台目を待っている押下)。
        private DeviceRecord _pendingRecord;
        private double _pendingTime;
        private double _ignorePressUntil;
        private string _lastPairText = NoLastPairText;

        private GUIStyle _titleStyle;
        private GUIStyle _headingStyle;
        private GUIStyle _rowStyle;
        private GUIStyle _noteStyle;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>通信チェック画面を作って、測り始める。閉じるときは、返した画面の GameObject を破棄する。</summary>
        internal static JoyConCheckScreen Create()
        {
            GameObject host = new(nameof(JoyConCheckScreen));
            return host.AddComponent<JoyConCheckScreen>();
        }

        private void Start()
        {
            AddConnectedRecords(Time.realtimeSinceStartupAsDouble);

            InputSystem.onEvent += OnInputEvent;
            Disposable.Create(() => InputSystem.onEvent -= OnInputEvent)
                .AddTo(this);
        }

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                ResetMeasurements(now);
                return;
            }

            AddConnectedRecords(now);

            foreach (DeviceRecord record in _records)
            {
                record.Prune(now);
            }
        }

        // ---------- 記録 ----------
        /// <summary>記録をすべて消して、今つながっているJoy-Conに番号を振り直す。</summary>
        private void ResetMeasurements(double now)
        {
            _records.Clear();
            _pairs.Clear();
            _pendingRecord = null;
            _ignorePressUntil = 0d;
            _lastPairText = NoLastPairText;
            AddConnectedRecords(now);
        }

        private void AddConnectedRecords(double now)
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is SwitchJoyConHID joyCon)
                {
                    FindOrAddRecord(joyCon, now);
                }
            }
        }

        private DeviceRecord FindOrAddRecord(SwitchJoyConHID joyCon, double now)
        {
            foreach (DeviceRecord record in _records)
            {
                if (record.Device == joyCon) return record;
            }

            DeviceRecord added = new(joyCon, _records.Count + ReferenceNumber, now);
            _records.Add(added);
            return added;
        }

        private void OnInputEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (device is not SwitchJoyConHID joyCon) return;

            if (!SwitchJoyConReportReader.TryReadStandardInput(
                    eventPtr, out uint buttons, out int batteryLevel, out bool isCharging))
            {
                return;
            }

            DeviceRecord record = FindOrAddRecord(joyCon, Time.realtimeSinceStartupAsDouble);
            if (record.AddReport(eventPtr.time, buttons, batteryLevel, isCharging))
            {
                RegisterPress(record, eventPtr.time);
            }
        }

        private void RegisterPress(DeviceRecord record, double time)
        {
            if (time < _ignorePressUntil) return;

            bool isWithinWindow = _pendingRecord != null && Math.Abs(time - _pendingTime) <= PairWindowSeconds;
            if (!isWithinWindow)
            {
                _pendingRecord = record;
                _pendingTime = time;
                return;
            }

            // 同じJoy-Conの別のボタンは数えない(最初の1つを残す)。
            if (record == _pendingRecord) return;

            AddPair(_pendingRecord, _pendingTime, record, time);
            _ignorePressUntil = Math.Max(time, _pendingTime) + PairCooldownSeconds;
            _pendingRecord = null;
        }

        private void AddPair(DeviceRecord first, double firstTime, DeviceRecord second, double secondTime)
        {
            bool isFirstLower = first.Number < second.Number;
            int lower = isFirstLower ? first.Number : second.Number;
            int higher = isFirstLower ? second.Number : first.Number;
            double difference = isFirstLower ? secondTime - firstTime : firstTime - secondTime;

            if (!_pairs.TryGetValue((lower, higher), out PairRecord pair))
            {
                pair = new PairRecord();
                _pairs.Add((lower, higher), pair);
            }

            pair.Add(difference);

            int slower = difference >= 0d ? higher : lower;
            int faster = difference >= 0d ? lower : higher;
            _lastPairText = $"直近の1回：#{slower} が #{faster} より {ToMilliseconds(Math.Abs(difference))} あとに届きました（この組は{pair.Count}回目）";
        }

        // ---------- 表示 ----------
        private void OnGUI()
        {
            EnsureStyles();

            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            Color previousContentColor = GUI.contentColor;

            float panelHeight = CalculatePanelHeight();
            // Joy-Conが多くて縦に収まらないときは、全体を縮める。
            float scale = Screen.height / Mathf.Max(ReferenceScreenHeight, panelHeight);
            GUI.depth = FrontGuiDepth;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            Rect panel = new(
                (Screen.width / scale - PanelWidth) * Half, (Screen.height / scale - panelHeight) * Half, PanelWidth, panelHeight);
            DrawBox(panel, PanelColor);

            double now = Time.realtimeSinceStartupAsDouble;
            float x = panel.x + Padding;
            float y = DrawLine(x, panel.y + Padding, TitleHeight, TitleText, _titleStyle);
            y = DrawStabilitySection(x, y + SectionGap, now);
            y = DrawDelaySection(x, y + SectionGap);
            DrawHintSection(x, y + SectionGap);

            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
            GUI.contentColor = previousContentColor;
        }

        /// <summary><see cref="OnGUI"/> で並べる内容に合わせた、板の高さ。並べる内容を変えたら、ここもそろえる。</summary>
        private float CalculatePanelHeight()
        {
            int deviceRows = Mathf.Max(1, _records.Count);
            int comparisonRows = Mathf.Max(1, _records.Count - 1);

            // 安定度は、列の見出しの行が1つ増える。遅れの差は、「直近の1回」の行が1つ増える。
            float stability = HeadingHeight + RowHeight * (deviceRows + 1) + NoteHeight * StabilityNotes.Length;
            float delay = HeadingHeight + NoteHeight * (DelayInstructions.Length + 1) + RowHeight * comparisonRows;
            float hint = HeadingHeight + NoteHeight * Hints.Length;

            return Padding * 2f + TitleHeight + SectionGap * SectionCount + stability + delay + hint;
        }

        private float DrawStabilitySection(float x, float y, double now)
        {
            y = DrawLine(x, y, HeadingHeight, StabilityHeadingText, _headingStyle);
            y = DrawCells(x, y, ColumnTitles, _noteStyle);

            if (_records.Count == 0)
            {
                y = DrawLine(x, y, RowHeight, NoDeviceText, _rowStyle);
            }

            foreach (DeviceRecord record in _records)
            {
                y = DrawDeviceRow(record, x, y, now);
            }

            return DrawNotes(x, y, StabilityNotes);
        }

        private float DrawDeviceRow(DeviceRecord record, float x, float y, double now)
        {
            if (now - record.LastPressTime < PressHighlightSeconds)
            {
                DrawBox(new Rect(x, y, ContentWidth, RowHeight), HighlightColor);
            }

            LinkQuality quality = Evaluate(record, now);
            bool hasValues = record.HasReport && quality != LinkQuality.Disconnected;

            string[] cells =
            {
                DescribeName(record),
                hasValues ? $"{record.GetReportsPerSecond(now):F0}回" : NoValueText,
                hasValues ? ToMilliseconds(record.GetLongestGapSeconds(now)) : NoValueText,
                hasValues ? $"{record.DropoutCount}回" : NoValueText,
                hasValues ? DescribeBattery(record) : NoValueText,
            };
            DrawCells(x, y, cells, _rowStyle);

            // 判定は最後の列に、色を付けて出す。
            float qualityX = x;
            for (int i = 0; i < cells.Length; i++)
            {
                qualityX += ColumnWidths[i];
            }

            GUI.contentColor = GetQualityColor(quality);
            GUI.Label(new Rect(qualityX, y, ColumnWidths[cells.Length], RowHeight), GetQualityLabel(quality), _rowStyle);
            GUI.contentColor = Color.white;

            return y + RowHeight;
        }

        private float DrawDelaySection(float x, float y)
        {
            y = DrawLine(x, y, HeadingHeight, DelayHeadingText, _headingStyle);
            y = DrawNotes(x, y, DelayInstructions);

            if (_records.Count < MinCompareDeviceCount)
            {
                y = DrawLine(x, y, RowHeight, NeedTwoDevicesText, _rowStyle);
            }

            foreach (DeviceRecord record in _records)
            {
                if (record.Number == ReferenceNumber) continue;

                GUI.contentColor = GetComparisonColor(record.Number);
                y = DrawLine(x, y, RowHeight, DescribeComparison(record.Number), _rowStyle);
                GUI.contentColor = Color.white;
            }

            return DrawLine(x, y, NoteHeight, _lastPairText, _noteStyle);
        }

        private void DrawHintSection(float x, float y)
        {
            y = DrawLine(x, y, HeadingHeight, HintHeadingText, _headingStyle);
            DrawNotes(x, y, Hints);
        }

        /// <summary>#<paramref name="number"/> を #1 と比べた結果の文。</summary>
        private string DescribeComparison(int number)
        {
            if (!_pairs.TryGetValue((ReferenceNumber, number), out PairRecord pair))
            {
                return $"#{number}：まだ測っていません";
            }

            double average = pair.AverageSeconds;
            string direction = average >= 0d ? "遅い" : "速い";
            string amount = $"平均 {ToMilliseconds(Math.Abs(average))} {direction}";

            if (pair.Count < RequiredPairCount)
            {
                return $"#{number}：測定中。あと{RequiredPairCount - pair.Count}回（いまのところ #1 より{amount}）";
            }

            if (Math.Abs(average) < NegligibleDifferenceSeconds)
            {
                return $"#{number}：#1 との差はほぼありません（{amount}、{pair.Count}回）";
            }

            int slower = average > 0d ? number : ReferenceNumber;
            return $"#{number}：#1 より{amount}（{pair.Count}回） → #{slower} が遅れています";
        }

        private Color GetComparisonColor(int number)
        {
            if (!_pairs.TryGetValue((ReferenceNumber, number), out PairRecord pair) || pair.Count < RequiredPairCount)
            {
                return Color.white;
            }

            return Math.Abs(pair.AverageSeconds) < NegligibleDifferenceSeconds ? GoodColor : CautionColor;
        }

        private static LinkQuality Evaluate(DeviceRecord record, double now)
        {
            if (!record.Device.added) return LinkQuality.Disconnected;
            if (record.GetElapsedSeconds(now) < MinMeasureSeconds) return LinkQuality.Measuring;
            if (record.GetSilentSeconds(now) >= NoSignalSeconds) return LinkQuality.NoSignal;

            double reportsPerSecond = record.GetReportsPerSecond(now);
            double longestGap = record.GetLongestGapSeconds(now);

            if (longestGap >= UnstableGapSeconds || reportsPerSecond < UnstableReportsPerSecond) return LinkQuality.Unstable;
            if (longestGap >= DropoutSeconds || reportsPerSecond < CautionReportsPerSecond) return LinkQuality.Caution;

            return LinkQuality.Good;
        }

        private static string GetQualityLabel(LinkQuality quality)
        {
            return quality switch
            {
                LinkQuality.Measuring => "計測中…",
                LinkQuality.Good => "良好",
                LinkQuality.Caution => "注意",
                LinkQuality.Unstable => "不安定",
                LinkQuality.NoSignal => "届いていない",
                LinkQuality.Disconnected => "切断",
                _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, null),
            };
        }

        private static Color GetQualityColor(LinkQuality quality)
        {
            return quality switch
            {
                LinkQuality.Measuring => NoteColor,
                LinkQuality.Good => GoodColor,
                LinkQuality.Caution => CautionColor,
                LinkQuality.Unstable => BadColor,
                LinkQuality.NoSignal => BadColor,
                LinkQuality.Disconnected => BadColor,
                _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, null),
            };
        }

        /// <summary>「#1 右(R) P1」のような、行の名前。プレイヤー番号は、割り当て済みのときだけ付く。</summary>
        private static string DescribeName(DeviceRecord record)
        {
            string side = record.Device.Side == Side.Left ? "左（L）" : "右（R）";
            string name = $"#{record.Number}　{side}";

            PlayerAgentRepository repository = PlayerAgentRepository.Instance;
            if (repository == null) return name;

            for (int i = 0; i < repository.PlayerAgents.Count; i++)
            {
                if (repository.PlayerAgents[i].AssignedDevice == record.Device) return $"{name}　P{i + 1}";
            }

            return name;
        }

        private static string DescribeBattery(DeviceRecord record)
        {
            string label = BatteryLabels[record.BatteryLevel];
            return record.IsCharging ? $"{label}（充電中）" : label;
        }

        private static string ToMilliseconds(double seconds)
        {
            return $"{seconds * MillisecondsPerSecond:F0}ミリ秒";
        }

        private static void DrawBox(Rect rect, Color color)
        {
            Color previousColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        /// <summary>横幅いっぱいの1行を描いて、次の行のy座標を返す。</summary>
        private static float DrawLine(float x, float y, float height, string text, GUIStyle style)
        {
            GUI.Label(new Rect(x, y, ContentWidth, height), text, style);
            return y + height;
        }

        private float DrawNotes(float x, float y, string[] notes)
        {
            foreach (string note in notes)
            {
                y = DrawLine(x, y, NoteHeight, note, _noteStyle);
            }

            return y;
        }

        /// <summary>表の1行を、左の列から順に描いて、次の行のy座標を返す。</summary>
        private static float DrawCells(float x, float y, string[] cells, GUIStyle style)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                GUI.Label(new Rect(x, y, ColumnWidths[i], RowHeight), cells[i], style);
                x += ColumnWidths[i];
            }

            return y + RowHeight;
        }

        /// <summary>GUIStyleは <see cref="OnGUI"/> の中でしか作れないので、最初の描画のときに作る。</summary>
        private void EnsureStyles()
        {
            if (_rowStyle != null) return;

            _titleStyle = CreateLabelStyle(TitleFontSize, Color.white);
            _headingStyle = CreateLabelStyle(HeadingFontSize, HeadingColor);
            _rowStyle = CreateLabelStyle(RowFontSize, Color.white);
            _noteStyle = CreateLabelStyle(NoteFontSize, NoteColor);
        }

        private static GUIStyle CreateLabelStyle(int fontSize, Color textColor)
        {
            GUIStyle style = new(GUI.skin.label) { fontSize = fontSize, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            style.normal.textColor = textColor;
            style.hover.textColor = textColor;
            return style;
        }
    }
}
