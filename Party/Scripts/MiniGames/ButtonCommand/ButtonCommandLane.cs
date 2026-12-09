using System.Collections.Generic;
using System.Globalization;

using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;
using TMPro;

using Party.AppCore;

namespace Party.ButtonCommand
{
    /// <summary>
    /// 指示ボタンの1人分の列(横長の帯)。左から、名前帯(プレイヤーカラー)・今のお題(ひし形を横に並べる)・ひとこと(「×」「クリア!」)・クリア数。
    /// 次に押すひし形には金色の枠を付け、押し終えたひし形は薄くしてチェックを重ねる。
    /// いつ何を出すかは <see cref="ButtonCommandGame"/> が決め、このクラスは見た目だけを担当する。
    /// </summary>
    public sealed class ButtonCommandLane
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        /// <summary>列の大きさ。並べ方は <see cref="ButtonCommandBoard"/> が決める。</summary>
        public static readonly Vector2 LaneSize = new(1720f, 172f);

        private const string CountFormat = "{0}回";
        private const string MissText = "×";
        private const string ClearText = "クリア!";
        // ひし形のあいだに置く、押す順番の矢印。
        private const string ArrowText = "›";
        private const float NameFontSize = 60f;
        private const float ArrowFontSize = 72f;
        private const float MissFontSize = 130f;
        private const float ClearFontSize = 84f;
        private const float CountFontSize = 96f;
        // 列の地の色は、プレイヤーカラーをこの割合だけ黒に寄せる(白い文字やボタンを読みやすくするため)。
        private const float LaneDarken = 0.55f;
        private const float LaneAlpha = 0.9f;
        // ひし形の地の色は、列の地の色をさらにこの割合だけ黒に寄せ、不透明にする。
        private const float SlotDarken = 0.35f;
        private const float OpaqueAlpha = 1f;
        // 隣り合うひし形の中心の間隔。
        private const float SlotPitch = 200f;
        // お題を置ける幅。ひし形が多くて収まらないときは、お題の並び全体を縮める。
        private const float CommandAreaWidth = 800f;
        private const float FullScale = 1f;
        private const float CursorPulseScale = 1.08f;
        private const float CursorPulseHalfSeconds = 0.35f;
        private const int InfiniteLoops = -1;
        private const float RowPunchStrength = 0.1f;
        private const float TextPunchStrength = 0.25f;
        private const float PunchSeconds = 0.3f;
        private const int PunchVibrato = 6;
        private const float PunchElasticity = 0.5f;
        private const float ShakeSeconds = 0.3f;
        private const float ShakeStrength = 14f;
        private const int ShakeVibrato = 20;
        private const float ShakeRandomness = 90f;
        private const int NoStepsPressed = 0;
        private const int InitialClearCount = 0;
        private const float Half = 0.5f;

        private static readonly Vector2 NameBarSize = new(180f, 172f);
        private static readonly Vector2 NameBarPosition = new(-770f, 0f);
        private static readonly Vector2 CommandAreaPosition = new(-250f, 0f);
        private static readonly Vector2 CursorSize = new(160f, 160f);
        private static readonly Vector2 ArrowSize = new(40f, 120f);
        private static readonly Vector2 FeedbackSize = new(340f, 160f);
        private static readonly Vector2 FeedbackPosition = new(330f, 0f);
        private static readonly Vector2 CountSize = new(340f, 150f);
        private static readonly Vector2 CountPosition = new(675f, 0f);
        // 名前帯はプレイヤーカラー(黄色もある)で塗るので、文字は暗い色にする。
        private static readonly Color NameTextColor = new(0.1f, 0.1f, 0.1f, 1f);
        private static readonly Color ArrowColor = new(1f, 1f, 1f, 0.6f);
        private static readonly Color CursorColor = new Color32(0xF7, 0xB5, 0x00, 0xFF);
        private static readonly Color MissColor = new Color32(0xFF, 0x6B, 0x6B, 0xFF);
        private static readonly Color ClearColor = new Color32(0xFF, 0xD8, 0x4D, 0xFF);
        private static readonly Color CountColor = Color.white;
        private static readonly Color LeaderCountColor = new Color32(0xFF, 0xD8, 0x4D, 0xFF);

        private readonly RectTransform _commandRow;
        private readonly Image _cursor;
        private readonly ButtonCommandSlot[] _slots;
        private readonly TextMeshProUGUI _feedbackText;
        private readonly TextMeshProUGUI _countText;
        private Tween _cursorPulseTween;
        private Tween _rowPunchTween;
        private Tween _rowShakeTween;
        private Tween _feedbackTween;
        private Tween _countPunchTween;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>列を組み立てる。お題は空(どのボタンも光っていない)、クリア数は0回、次に押す場所の枠は隠した状態で作る。</summary>
        /// <param name="parent">Canvas。</param>
        /// <param name="playerIndex">この列のプレイヤー番号。名前帯に「P1」のように出す。</param>
        /// <param name="position">Canvas の中での位置。</param>
        /// <param name="commandLength">1題のボタンの数。この数だけひし形を並べる。</param>
        /// <param name="playerColor">名前帯と列の地の色。</param>
        /// <param name="font">文字のフォント。null なら TextMesh Pro の既定のフォント。</param>
        /// <param name="buttonSprite">ボタンの丸の画像。null なら四角になる。</param>
        public ButtonCommandLane(
            Transform parent, int playerIndex, Vector2 position, int commandLength, Color playerColor, TMP_FontAsset font, Sprite buttonSprite)
        {
            string playerLabel = PlayerLabelHelper.For(playerIndex);

            Color laneColor = Color.Lerp(playerColor, Color.black, LaneDarken);
            laneColor.a = LaneAlpha;
            Image lane = ButtonCommandUiFactory.CreateImage($"Lane_{playerLabel}", parent, null, laneColor, LaneSize, position);

            Image nameBar = ButtonCommandUiFactory.CreateImage("NameBar", lane.transform, null, playerColor, NameBarSize, NameBarPosition);
            TextMeshProUGUI nameText = ButtonCommandUiFactory.CreateText(
                "NameText", nameBar.transform, font, NameFontSize, NameTextColor, NameBarSize, Vector2.zero);
            nameText.text = playerLabel;

            _commandRow = ButtonCommandUiFactory.CreateRect("CommandRow", lane.transform, Vector2.zero, CommandAreaPosition);
            // 枠は、ひし形より先に作って奥に描く(ひし形のまわりに、金色のふちとして見える)。
            _cursor = ButtonCommandUiFactory.CreateImage("Cursor", _commandRow, null, CursorColor, CursorSize, Vector2.zero);
            _cursor.gameObject.SetActive(false);

            Color slotColor = Color.Lerp(laneColor, Color.black, SlotDarken);
            slotColor.a = OpaqueAlpha;
            _slots = CreateSlots(_commandRow, commandLength, slotColor, font, buttonSprite);
            FitCommandRow(commandLength);

            _feedbackText = ButtonCommandUiFactory.CreateText(
                "FeedbackText", lane.transform, font, ClearFontSize, ClearColor, FeedbackSize, FeedbackPosition);
            _countText = ButtonCommandUiFactory.CreateText(
                "CountText", lane.transform, font, CountFontSize, CountColor, CountSize, CountPosition);
            SetCountText(InitialClearCount);
        }

        /// <summary>新しいお題を出す(まだ1つも押していない状態)。お題が変わったと分かるように、ひし形の並びを弾ませる。</summary>
        /// <param name="command">ひし形と同じ数のボタン。左から押す順。</param>
        public void ShowCommand(IReadOnlyList<ControllerInput> command)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].ShowButton(command[i]);
            }

            ShowProgress(NoStepsPressed);
            StartCursorPulse();
            Punch(_commandRow, RowPunchStrength, ref _rowPunchTween);
        }

        /// <summary>正しいボタンを押したとき。押し終えたひし形にチェックを付け、枠を次のひし形へ進める。</summary>
        /// <param name="pressedSteps">今のお題で押し終えたボタンの数(1以上、ひし形の数より小さい)。</param>
        public void ShowStep(int pressedSteps)
        {
            ShowProgress(pressedSteps);
            _slots[pressedSteps - 1].PunchCheck();
        }

        /// <summary>ミスしたとき。チェックを全部外して枠を1つ目へ戻し、お題の並びを揺らして「×」を出す。</summary>
        /// <param name="visibleSeconds">「×」を見せる秒数。</param>
        public void ShowMiss(float visibleSeconds)
        {
            ShowProgress(NoStepsPressed);

            if (_rowShakeTween != null && _rowShakeTween.IsActive()) _rowShakeTween.Complete();
            _rowShakeTween = _commandRow
                .DOShakeAnchorPos(ShakeSeconds, ShakeStrength, ShakeVibrato, ShakeRandomness)
                .SetLink(_commandRow.gameObject);

            ShowFeedback(MissText, MissColor, MissFontSize, visibleSeconds);
        }

        /// <summary>1題クリアしたとき。クリア数を増やし、次のお題に変えて「クリア!」を出す。</summary>
        /// <param name="clearCount">クリアした回数(増やしたあとの値)。</param>
        /// <param name="nextCommand">次のお題。</param>
        /// <param name="visibleSeconds">「クリア!」を見せる秒数。</param>
        public void ShowClear(int clearCount, IReadOnlyList<ControllerInput> nextCommand, float visibleSeconds)
        {
            SetCountText(clearCount);
            Punch(_countText.rectTransform, TextPunchStrength, ref _countPunchTween);

            ShowCommand(nextCommand);
            ShowFeedback(ClearText, ClearColor, ClearFontSize, visibleSeconds);
        }

        /// <summary>クリア数で単独トップなら、クリア数を金色にする。</summary>
        public void SetLeader(bool isLeader)
        {
            _countText.color = isLeader ? LeaderCountColor : CountColor;
        }

        /// <summary>次に押す場所の枠を消す(決着したとき)。</summary>
        public void StopCursor()
        {
            if (_cursorPulseTween != null && _cursorPulseTween.IsActive()) _cursorPulseTween.Kill();
            _cursor.gameObject.SetActive(false);
        }

        /// <summary>左から <paramref name="pressedSteps"/> 個のひし形を押し終えた見た目にし、枠をその次のひし形に合わせる。</summary>
        private void ShowProgress(int pressedSteps)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].SetDone(i < pressedSteps);
            }

            int cursorIndex = Mathf.Min(pressedSteps, _slots.Length - 1);
            _cursor.rectTransform.anchoredPosition = _slots[cursorIndex].Position;
        }

        /// <summary>枠を出し、ゆっくり大きくなったり小さくなったりさせる(すでに動いていれば、そのまま)。</summary>
        private void StartCursorPulse()
        {
            _cursor.gameObject.SetActive(true);
            if (_cursorPulseTween != null && _cursorPulseTween.IsActive()) return;

            RectTransform cursorRect = _cursor.rectTransform;
            cursorRect.localScale = Vector3.one;
            _cursorPulseTween = cursorRect
                .DOScale(CursorPulseScale, CursorPulseHalfSeconds)
                .SetEase(Ease.InOutSine)
                .SetLoops(InfiniteLoops, LoopType.Yoyo)
                .SetLink(_cursor.gameObject);
        }

        /// <summary>ひとことを弾ませて出し、<paramref name="visibleSeconds"/> 秒たったら消す。前のひとことが出ていたら、置き換える。</summary>
        private void ShowFeedback(string text, Color color, float fontSize, float visibleSeconds)
        {
            if (_feedbackTween != null && _feedbackTween.IsActive()) _feedbackTween.Kill();

            RectTransform feedbackRect = _feedbackText.rectTransform;
            feedbackRect.localScale = Vector3.one;
            _feedbackText.text = text;
            _feedbackText.color = color;
            _feedbackText.fontSizeMax = fontSize;
            _feedbackText.fontSize = fontSize;

            _feedbackTween = DOTween.Sequence()
                .Insert(0f, feedbackRect.DOPunchScale(Vector3.one * TextPunchStrength, PunchSeconds, PunchVibrato, PunchElasticity))
                .InsertCallback(Mathf.Max(0f, visibleSeconds), HideFeedback)
                .SetLink(_feedbackText.gameObject);
        }

        private void HideFeedback()
        {
            _feedbackText.text = string.Empty;
        }

        private void SetCountText(int clearCount)
        {
            _countText.text = string.Format(CultureInfo.InvariantCulture, CountFormat, clearCount);
        }

        /// <summary>お題が長くて、置ける幅に収まらないときは、お題の並び全体を縮める(既定の4個なら縮めない)。</summary>
        private void FitCommandRow(int commandLength)
        {
            float rowWidth = SlotPitch * (commandLength - 1) + CursorSize.x * CursorPulseScale;
            float scale = Mathf.Min(FullScale, CommandAreaWidth / rowWidth);
            _commandRow.localScale = Vector3.one * scale;
        }

        /// <summary>ひし形を、お題の並びの中央にそろえて左から並べ、あいだに矢印を置く。</summary>
        private static ButtonCommandSlot[] CreateSlots(
            Transform commandRow, int commandLength, Color slotColor, TMP_FontAsset font, Sprite buttonSprite)
        {
            ButtonCommandSlot[] slots = new ButtonCommandSlot[commandLength];
            float firstX = -SlotPitch * (commandLength - 1) * Half;
            for (int i = 0; i < commandLength; i++)
            {
                float x = firstX + SlotPitch * i;
                if (i > 0)
                {
                    TextMeshProUGUI arrow = ButtonCommandUiFactory.CreateText(
                        $"Arrow_{i}", commandRow, font, ArrowFontSize, ArrowColor, ArrowSize, new Vector2(x - SlotPitch * Half, 0f));
                    arrow.text = ArrowText;
                }

                slots[i] = new ButtonCommandSlot(commandRow, i, new Vector2(x, 0f), slotColor, buttonSprite);
            }

            return slots;
        }

        /// <summary>「ぽよん」と弾ませる。前の弾みが残っていたら、元の大きさに戻してから始める。</summary>
        private static void Punch(Transform target, float strength, ref Tween punchTween)
        {
            if (punchTween != null && punchTween.IsActive()) punchTween.Complete();

            punchTween = target
                .DOPunchScale(Vector3.one * strength, PunchSeconds, PunchVibrato, PunchElasticity)
                .SetLink(target.gameObject);
        }
    }
}
