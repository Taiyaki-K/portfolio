using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// 【運営用】タイトル画面(Lobby)でF1キーを押すと開くデバッグメニュー。ビルドした後(Development Buildではない配布用のビルドでも)に、
    /// 優勝に必要な勝利数(<see cref="GameSession.WinThreshold"/>)を変えられる。
    /// 開けるのはセッションが始まっていない間だけで、開いたままゲームが始まったら自動で閉じる。
    /// ResultとFinalResultの星の並びは、閾値の数に合わせて変わる(<see cref="RankBoard"/> / <see cref="PodiumSlot"/>)。
    /// 再生開始時に自動で生成される(シーンへの配置は不要)。メニューの操作はマウス。
    /// 開いている間は画面全体に半透明の板を敷き、後ろのuGUI(Lobbyの人数カードなど)がクリックされないようにする。
    /// 板で止まらない「どのボタンでも」の入力(<see cref="TitlePanel"/>)は、<see cref="IsMenuInput"/> を見て無視する。
    /// 変えた値は保存しない(アプリを起動し直すと、BootstrapシーンのGameSessionに設定した値へ戻る)。
    /// </summary>
    public sealed class DebugMenuOverlay : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string TitleText = "デバッグメニュー (F1: 閉じる)";
        private const string WinThresholdText = "優勝に必要な勝利数";
        private const string StepFormat = "+0;-0";
        private const int SmallStep = 1;
        private const int LargeStep = 10;
        private const string NoteText = "アプリを起動し直すと、元の値に戻ります。";

        private const float ReferenceScreenHeight = 1080f;
        private const float Half = 0.5f;
        private const float PanelWidth = 900f;
        private const float PanelHeight = 270f;
        private const float Padding = 32f;
        private const float RowHeight = 48f;
        private const float TitleY = 24f;
        private const float ThresholdRowY = 100f;
        private const float NoteY = 198f;
        private const float ThresholdLabelWidth = 330f;
        private const float StepButtonWidth = 96f;
        private const float StepButtonHeight = 72f;
        private const float StepButtonGap = 4f;
        private const float ValueWidth = 110f;
        private const int TitleFontSize = 32;
        private const int FontSize = 28;
        private const int NoteFontSize = 22;
        private const int ValueFontSize = 48;
        private const int ButtonFontSize = 36;
        private const int FrontGuiDepth = -1000;
        private const int BlockerSortingOrder = short.MaxValue;

        private static readonly Color BlockerColor = new(0f, 0f, 0f, 0.4f);
        private static readonly Color PanelColor = new(0.08f, 0.08f, 0.12f, 0.96f);

        private static DebugMenuOverlay _instance;

        private GameObject _clickBlocker;
        private GUIStyle _titleStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _valueStyle;
        private GUIStyle _noteStyle;
        private GUIStyle _buttonStyle;
        private bool _isVisible;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInstance()
        {
            if (_instance != null) return;

            GameObject host = new(nameof(DebugMenuOverlay));
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<DebugMenuOverlay>();
        }

        private void Awake()
        {
            _clickBlocker = CreateClickBlocker(transform);
        }

        /// <summary>
        /// その押下を、メニューのための操作として扱うか。開閉のF1キーは常に、メニューを開いている間はすべてのボタンが当てはまる。
        /// 入力デバイスを直接読んで「どのボタンでも」反応する画面は、これが true の押下を無視する
        /// (無視しないと、F1でメニューを開いたり、メニューのボタンをクリックしたりするだけで、後ろの画面も進んでしまう)。
        /// F1を常に当てはめるのは、閉じる操作のとき、このクラスの Update が先に走ってメニューが閉じた後でも無視できるようにするため。
        /// </summary>
        internal static bool IsMenuInput(InputControl control)
        {
            if (_instance != null && _instance._isVisible) return true;

            return control.device is Keyboard keyboard && control == keyboard.f1Key;
        }

        private void Update()
        {
            GameSession session = GameSession.Instance;
            if (session == null || session.IsSessionActive)
            {
                SetVisible(false);
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f1Key.wasPressedThisFrame) return;

            SetVisible(!_isVisible);
        }

        private void SetVisible(bool isVisible)
        {
            _isVisible = isVisible;
            _clickBlocker.SetActive(isVisible);
        }

        private void OnGUI()
        {
            GameSession session = GameSession.Instance;
            if (!_isVisible || session == null) return;

            EnsureStyles();

            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;

            GUI.depth = FrontGuiDepth;
            float scale = Screen.height / ReferenceScreenHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            Rect panel = new(
                (Screen.width / scale - PanelWidth) * Half, (ReferenceScreenHeight - PanelHeight) * Half, PanelWidth, PanelHeight);

            GUI.color = PanelColor;
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;

            float x = panel.x + Padding;
            float width = panel.width - Padding * 2f;
            GUI.Label(new Rect(x, panel.y + TitleY, width, RowHeight), TitleText, _titleStyle);
            DrawWinThresholdRow(session, x, panel.y + ThresholdRowY);
            GUI.Label(new Rect(x, panel.y + NoteY, width, RowHeight), NoteText, _noteStyle);

            GUI.color = previousColor;
            GUI.matrix = previousMatrix;
        }

        /// <summary>「優勝に必要な勝利数 [-10] [-1] 5 [+1] [+10]」の行。</summary>
        private void DrawWinThresholdRow(GameSession session, float x, float y)
        {
            GUI.Label(new Rect(x, y, ThresholdLabelWidth, StepButtonHeight), WinThresholdText, _labelStyle);
            x += ThresholdLabelWidth;

            x = DrawStepButton(session, -LargeStep, x, y);
            x = DrawStepButton(session, -SmallStep, x, y);

            GUI.Label(new Rect(x, y, ValueWidth, StepButtonHeight), session.WinThreshold.ToString(), _valueStyle);
            x += ValueWidth;

            x = DrawStepButton(session, SmallStep, x, y);
            DrawStepButton(session, LargeStep, x, y);
        }

        /// <summary>勝利数を <paramref name="step"/> だけ増減するボタン。その向きの端に着いていたら無効にする。次のボタンを置くx座標を返す。</summary>
        private float DrawStepButton(GameSession session, int step, float x, float y)
        {
            int winThreshold = session.WinThreshold;

            GUI.enabled = step < 0 ? winThreshold > GameSession.MinWinThreshold : winThreshold < GameSession.MaxWinThreshold;
            if (GUI.Button(new Rect(x, y, StepButtonWidth, StepButtonHeight), step.ToString(StepFormat), _buttonStyle))
            {
                session.SetWinThreshold(winThreshold + step);
            }

            GUI.enabled = true;
            return x + StepButtonWidth + StepButtonGap;
        }

        /// <summary>GUIStyleは <see cref="OnGUI"/> の中でしか作れないので、最初の描画のときに作る。</summary>
        private void EnsureStyles()
        {
            if (_labelStyle != null) return;

            _labelStyle = CreateLabelStyle(FontSize, TextAnchor.MiddleLeft);
            _titleStyle = CreateLabelStyle(TitleFontSize, TextAnchor.MiddleLeft);
            _valueStyle = CreateLabelStyle(ValueFontSize, TextAnchor.MiddleCenter);
            _noteStyle = CreateLabelStyle(NoteFontSize, TextAnchor.MiddleLeft);
            _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = ButtonFontSize };
        }

        private static GUIStyle CreateLabelStyle(int fontSize, TextAnchor alignment)
        {
            GUIStyle style = new(GUI.skin.label) { fontSize = fontSize, alignment = alignment, wordWrap = true };
            style.normal.textColor = Color.white;
            style.hover.textColor = Color.white;
            return style;
        }

        /// <summary>
        /// 後ろのuGUIへのクリックを止める、画面いっぱいの半透明の板を作る(最初は非表示)。
        /// OnGUIのボタンはuGUIと別の仕組みなので、これが無いと、同じクリックが後ろのボタンにも届く。
        /// </summary>
        private static GameObject CreateClickBlocker(Transform parent)
        {
            GameObject blocker = new("ClickBlocker", typeof(Canvas), typeof(GraphicRaycaster));
            blocker.transform.SetParent(parent, false);

            Canvas canvas = blocker.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = BlockerSortingOrder;

            Image panel = RuntimeUiBuilder.CreateImage("Panel", blocker.transform, null, BlockerColor, Vector2.zero, Vector2.zero);
            RuntimeUiBuilder.Stretch(panel.rectTransform, Vector2.zero, Vector2.zero);
            panel.raycastTarget = true;

            blocker.SetActive(false);
            return blocker;
        }
    }
}
