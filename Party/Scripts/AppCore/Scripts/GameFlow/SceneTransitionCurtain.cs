using System;
using System.Collections.Generic;
using System.Threading;

using UnityEngine;
using UnityEngine.UI;

using Cysharp.Threading.Tasks;
using DG.Tweening;
using KanKikuchi.AudioManager;

namespace Party.AppCore
{
    /// <summary>
    /// シーン遷移の幕(黄色い帯の斜めワイプ)。シーンの切り替えを、帯が画面を覆っている間に行って隠す。
    /// 流れは「幕を閉じる(帯が左の画面外から入ってきて画面を覆う)→ 幕の裏で読み込む → 幕を開く(帯がそのまま右へ抜けていく)」。
    /// 見た目はタイトル画面と同じ切り絵風で、黄色の地にタイトル背景と同じストライプと水玉を敷き、両端にプレイヤーの4色のリボン
    /// (外側からP1〜P4、濃紺の線で区切る)を付け、進む向き(右)へずらした影を落とす。
    /// <see cref="GameSession"/> が起動時に作り(シーンには置かない)、シーンをまたいで残る。
    /// 幕は専用の Canvas(Screen Space - Overlay・Sort Order 最大)に描くので、各シーンの Canvas より必ず手前に出る。クリックは拾わない。
    /// 演出は <c>Time.timeScale</c> の影響を受けない時間で進む
    /// (コントローラーの切断で一時停止している間に Esc でタイトルへ戻っても、幕が閉じたまま止まらないように)。
    /// 読み込み直後の重いフレームで帯が飛ばないよう、幕はフレームの時間が落ち着いてから開き、1フレームで進む時間にも上限を付けている。
    /// 遷移の途中に次の遷移が来たら、途中の遷移を打ち切り、幕は新しい遷移が今の位置から引き継ぐ。
    /// 失敗やキャンセルで遷移が止まったときも、幕を開けておく(閉じたまま残さない)。
    /// 画面側は <see cref="WaitUntilOpenedAsync"/> で、幕が開き切るのを待てる(カウントダウンや入力の受付を、幕が開いてから始めるため)。
    /// 効果音は、幕が閉じ始める瞬間と開き始める瞬間に鳴らす(<see cref="Settings"/> の欄。空なら鳴らさない)。
    /// コントローラーの切断で一時停止している間(<c>AudioListener.pause</c>)は鳴らさない(止まった音が、一時停止が解けた瞬間に遅れて鳴らないように)。
    /// </summary>
    internal sealed class SceneTransitionCurtain : MonoBehaviour
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>
        /// 幕の秒数・色・模様の画像。<see cref="GameSession"/> の Inspector で変える(再生中に変えた場合は、次に幕が閉じるときから反映される)。
        /// 画像とパレットは、タイトル背景(<c>BackgroundCanvas</c>)・Lobby と同じアセットを使う。
        /// </summary>
        [Serializable]
        internal sealed class Settings
        {
            [SerializeField, Min(0f), Tooltip("幕が閉じる秒数(黄色い帯が左の画面外から入ってきて、画面を覆うまで)。")]
            private float _closeSeconds = DefaultCloseSeconds;
            [SerializeField, Min(0f), Tooltip("幕が開く秒数(帯が右へ抜けて、次の画面が見えきるまで)。")]
            private float _openSeconds = DefaultOpenSeconds;
            [SerializeField, Tooltip("帯の地の色。既定は、タイトル・Overview・Result の背景と同じ黄色。")]
            private Color _bandColor = DefaultBandColor;
            [SerializeField, Tooltip("縁の線・リボンの区切り・ずらし影の色。既定は、UIの輪郭と同じ濃紺。")]
            private Color _edgeColor = DefaultEdgeColor;
            [SerializeField, Tooltip("帯の両端のリボンに使うプレイヤーカラー(外側からP1〜P4)。空なら、リボンを帯の地の色で塗る。")]
            private PlayerColorPalette _palette;
            [SerializeField, Tooltip("帯に敷くストライプのタイル画像(タイトル背景と同じ TitleStripeTile。Wrap Mode が Repeat のもの)。空ならストライプなし。")]
            private Texture _stripeTile;
            [SerializeField, Tooltip("ストライプの色。既定は、タイトル背景と同じ。")]
            private Color _stripeColor = DefaultStripeColor;
            [SerializeField, Tooltip("帯に敷く水玉のタイル画像(タイトル背景と同じ TitleDotTile)。空なら水玉なし。")]
            private Texture _dotTile;
            [SerializeField, Tooltip("水玉の色。既定は、タイトル背景と同じ(半透明)。")]
            private Color _dotColor = DefaultDotColor;

            [Header("効果音(空なら鳴らさない)")]
            [SerializeField, Tooltip("幕が閉じ始める瞬間(黄色い帯が左から入ってくるとき)に鳴らす音。起動直後のタイトルへの遷移でも鳴る。切断の一時停止中にEscで戻るときは鳴らない。")]
            private AudioClip _closeSe;
            [SerializeField, Tooltip("幕が開き始める瞬間(読み込みが終わって、帯が右へ抜け始めるとき)に鳴らす音。")]
            private AudioClip _openSe;
            [SerializeField, Range(MinSeVolume, MaxSeVolume), Tooltip("幕の音(閉じる・開くの両方)の大きさ。1でそのままの大きさ、0.5で半分。全体のSE音量(AudioManagerSetting の Base Volume)に、さらに掛かる。")]
            private float _seVolume = DefaultSeVolume;

            public float CloseSeconds => _closeSeconds;
            public float OpenSeconds => _openSeconds;
            public Color BandColor => _bandColor;
            public Color EdgeColor => _edgeColor;
            public PlayerColorPalette Palette => _palette;
            public Texture StripeTile => _stripeTile;
            public Color StripeColor => _stripeColor;
            public Texture DotTile => _dotTile;
            public Color DotColor => _dotColor;
            public AudioClip CloseSe => _closeSe;
            public AudioClip OpenSe => _openSe;
            public float SeVolume => _seVolume;
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        // 0.3秒では速すぎて、リボンが目で追えなかったので、少し遅くした。
        private const float DefaultCloseSeconds = 0.45f;
        private const float DefaultOpenSeconds = 0.45f;
        private const float MinSeVolume = 0f;
        private const float MaxSeVolume = 1f;
        private const float DefaultSeVolume = 1f;
        private const int TopmostSortingOrder = short.MaxValue;
        private const float DefaultScaleFactor = 1f;

        /// <summary>帯の傾き(縦からの角度)。帯の辺は、上が右へ倒れる向き(「/」)になる。</summary>
        private const float BandTiltDegrees = 17f;

        // 縁の飾り(外側から): 縁の線 → P1〜P4 のリボン(間に区切りの線)→ 帯の地との境の線。先頭(右)と後ろ(左)で左右対称。
        private const int RibbonCount = PlayerCountRule.Max;
        private const float OuterLineWidth = 22f;
        private const float RibbonWidth = 64f;
        private const float SeparatorWidth = 8f;
        private const float InnerLineWidth = 12f;
        /// <summary>片側の縁の飾り全体の幅。</summary>
        private const float TrimWidth = OuterLineWidth + RibbonWidth * RibbonCount + SeparatorWidth * (RibbonCount - 1) + InnerLineWidth;

        /// <summary>ずらし影を、帯の進む向き(右)へずらす距離。</summary>
        private const float ShadowOffset = 48f;
        /// <summary>ずらし影の濃さ(縁の色の不透明度に掛ける)。</summary>
        private const float ShadowAlpha = 0.35f;

        /// <summary>模様のタイルを、画面の幅にいくつ並べるか(タイトル背景の BackgroundCanvas と同じ)。</summary>
        private const float StripeTilesAcrossScreen = 5f;
        private const float DotTilesAcrossScreen = 7f;

        /// <summary>画面の外へ出すときに、画面の端から余分に離す距離。</summary>
        private const float OffscreenMargin = 40f;
        private const float Half = 0.5f;
        private const float BothSides = 2f;
        private const float MinAnchor = 0f;
        private const float MaxAnchor = 1f;
        private const float Rightward = 1f;
        private const float Leftward = -1f;
        private const float CoveredX = 0f;

        /// <summary>帯の進み具合: 左の画面外にいる。</summary>
        private const float EnteringProgress = 0f;
        /// <summary>帯の進み具合: 画面全体を覆っている(幕が閉じている)。</summary>
        private const float CoveredProgress = 1f;
        /// <summary>帯の進み具合: 右の画面外へ抜けた(幕が開いている。待機中)。</summary>
        private const float OpenedProgress = 2f;

        /// <summary>帯を動かすとき、1フレームで進める時間の上限(30fps相当)。重いフレームがあっても、帯が一気に飛ばず、その分ゆっくり進む。</summary>
        private const float MaxStepSeconds = 1f / 30f;
        /// <summary>読み込み後、このフレーム時間(20fps相当)以下のフレームが続いたら「落ち着いた」とみなして、幕を開き始める。</summary>
        private const float SettledFrameSeconds = 0.05f;
        private const int RequiredSettledFrames = 2;
        /// <summary>落ち着くのを待つ時間の上限。重い状態が続いても、これだけ待ったら幕を開く。</summary>
        private const float MaxSettleWaitSeconds = 0.5f;

        private const Ease CloseEase = Ease.OutQuad;
        private const Ease OpenEase = Ease.InQuad;
        private const string BandObjectName = "Band";
        private const string ShadowObjectName = "Shadow";
        private const string BodyObjectName = "Body";
        private const string PatternObjectName = "Pattern";
        private const string StripesObjectName = "Stripes";
        private const string DotsObjectName = "Dots";
        private const string LeadingSideName = "Leading";
        private const string TrailingSideName = "Trailing";

        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        private static readonly Color DefaultBandColor = new Color32(0xFF, 0xCF, 0x4A, 0xFF);
        private static readonly Color DefaultEdgeColor = new Color32(0x22, 0x20, 0x3A, 0xFF);
        private static readonly Color DefaultStripeColor = new Color32(0xF4, 0xB2, 0x2B, 0xFF);
        private static readonly Color DefaultDotColor = new Color32(0xE9, 0xA1, 0x1B, 0x7F);

        private static SceneTransitionCurtain _instance;

        private Settings _settings;
        private Canvas _canvas;
        /// <summary>動かす入れ物(傾けてある)。子に、ずらし影と帯の地を持つ。</summary>
        private RectTransform _band;
        private Image _shadow;
        private Image _body;
        /// <summary>模様の入れ物。帯の傾きを打ち消して、画面に対してタイトル背景と同じ向きで敷く。</summary>
        private RectTransform _pattern;
        private RawImage _stripes;
        private RawImage _dots;
        /// <summary>縁の線とリボンの区切り(濃紺で塗るもの)。</summary>
        private readonly List<Image> _inkLines = new();
        /// <summary>リボン。要素の番号がプレイヤー番号(0 = P1)。</summary>
        private Image[] _leadingRibbons;
        private Image[] _trailingRibbons;
        private CancellationTokenSource _transitionCts;
        /// <summary>帯の動きの通し番号。新しい動きが始まると増え、古い動きはそれに気づいて止まる。</summary>
        private int _moveId;
        private float _progress = OpenedProgress;
        private float _enterX;
        private float _exitX;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>遷移の途中(幕を閉じ始めてから、開き切るまで)かどうか。</summary>
        public bool IsTransitioning => _transitionCts != null;

        private static bool IsAnyTransitioning => _instance != null && _instance.IsTransitioning;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Domain Reload が無効なので、前回の再生の参照を残さない。
            _instance = null;
        }

        /// <summary>
        /// 幕を作る。<paramref name="parent"/> は、シーンをまたいで残るオブジェクト(<see cref="GameSession"/>)にする。
        /// </summary>
        public static SceneTransitionCurtain Create(Transform parent, Settings settings)
        {
            // 設定を済ませてから有効にする(CanvasScaler が初期設定のまま一度、拡大率を計算しないように)。
            GameObject root = new GameObject(nameof(SceneTransitionCurtain), typeof(RectTransform));
            root.SetActive(false);
            root.transform.SetParent(parent, false);

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = TopmostSortingOrder;

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;

            if (settings.Palette == null || settings.StripeTile == null || settings.DotTile == null)
            {
                Debug.LogWarning("[SceneTransitionCurtain] GameSession の Curtain Settings で、Palette / Stripe Tile / Dot Tile のどれかが未設定です。未設定の飾りは出ません。");
            }

            SceneTransitionCurtain curtain = root.AddComponent<SceneTransitionCurtain>();
            curtain.Build(canvas, settings);
            root.SetActive(true);

            _instance = curtain;
            return curtain;
        }

        private void Build(Canvas canvas, Settings settings)
        {
            _canvas = canvas;
            _settings = settings;

            // 動かす入れ物。縦の辺が「/」になるよう傾ける。UIのZ回転は、正の値が反時計回り。
            _band = RuntimeUiBuilder.CreateRect(BandObjectName, transform, Vector2.zero, Vector2.zero);
            _band.localRotation = Quaternion.Euler(0f, 0f, -BandTiltDegrees);

            // ずらし影は、帯の地の後ろに、同じ形で進む向き(右)へずらして置く。
            _shadow = CreateStretchedImage(ShadowObjectName, _band);
            _shadow.rectTransform.anchoredPosition = new Vector2(ShadowOffset, 0f);

            // 帯の地。傾けずに敷いた模様が帯の形からはみ出さないよう、Mask で帯の形に切り抜く。
            _body = CreateStretchedImage(BodyObjectName, _band);
            Mask bodyMask = _body.gameObject.AddComponent<Mask>();
            bodyMask.showMaskGraphic = true;

            _pattern = RuntimeUiBuilder.CreateRect(PatternObjectName, _body.rectTransform, Vector2.zero, Vector2.zero);
            _pattern.localRotation = Quaternion.Euler(0f, 0f, BandTiltDegrees);
            _stripes = CreatePatternLayer(StripesObjectName);
            _dots = CreatePatternLayer(DotsObjectName);

            _leadingRibbons = BuildTrim(LeadingSideName, MaxAnchor);
            _trailingRibbons = BuildTrim(TrailingSideName, MinAnchor);

            ApplyStyle();
            SetProgress(OpenedProgress);
        }

        /// <summary>親いっぱいに広げた、単色(スプライトなし)の Image を作る。色は <see cref="ApplyStyle"/> で塗る。</summary>
        private static Image CreateStretchedImage(string objectName, RectTransform parent)
        {
            Image image = RuntimeUiBuilder.CreateImage(objectName, parent, null, Color.white, Vector2.zero, Vector2.zero);
            RuntimeUiBuilder.Stretch(image.rectTransform, Vector2.zero, Vector2.zero);
            return image;
        }

        /// <summary>模様の入れ物いっぱいに広げた、タイル画像を敷き詰める RawImage を作る。</summary>
        private RawImage CreatePatternLayer(string objectName)
        {
            RectTransform rect = RuntimeUiBuilder.CreateRect(objectName, _pattern, Vector2.zero, Vector2.zero);
            RuntimeUiBuilder.Stretch(rect, Vector2.zero, Vector2.zero);

            RawImage layer = rect.gameObject.AddComponent<RawImage>();
            layer.raycastTarget = false;
            return layer;
        }

        /// <summary>
        /// 帯の片側の縁の飾りを作り、リボン(要素の番号がプレイヤー番号)を返す。<paramref name="edgeAnchorX"/> が 1 なら右の辺(進む向きの先頭)、0 なら左の辺。
        /// 外側から順に、縁の線 → P1〜P4 のリボン(間に区切りの線)→ 帯の地との境の線、と並べる。
        /// </summary>
        private Image[] BuildTrim(string sideName, float edgeAnchorX)
        {
            Image[] ribbons = new Image[RibbonCount];
            float offsetFromEdge = AddInkLine($"{sideName}OuterLine", edgeAnchorX, 0f, OuterLineWidth);

            for (int playerIndex = 0; playerIndex < RibbonCount; playerIndex++)
            {
                if (playerIndex > 0)
                {
                    offsetFromEdge = AddInkLine($"{sideName}Separator{playerIndex}", edgeAnchorX, offsetFromEdge, SeparatorWidth);
                }

                ribbons[playerIndex] = CreateEdgeStripe(
                    $"{sideName}Ribbon{PlayerLabelHelper.For(playerIndex)}", edgeAnchorX, offsetFromEdge, RibbonWidth);
                offsetFromEdge += RibbonWidth;
            }

            AddInkLine($"{sideName}InnerLine", edgeAnchorX, offsetFromEdge, InnerLineWidth);
            return ribbons;
        }

        /// <summary>濃紺で塗る線を足し、その内側の端(辺からの距離)を返す。</summary>
        private float AddInkLine(string objectName, float edgeAnchorX, float offsetFromEdge, float width)
        {
            _inkLines.Add(CreateEdgeStripe(objectName, edgeAnchorX, offsetFromEdge, width));
            return offsetFromEdge + width;
        }

        /// <summary>帯の辺に沿った細い帯を、辺から <paramref name="offsetFromEdge"/> だけ内側に作る。</summary>
        private Image CreateEdgeStripe(string objectName, float edgeAnchorX, float offsetFromEdge, float width)
        {
            Image stripe = RuntimeUiBuilder.CreateImage(objectName, _body.rectTransform, null, Color.white, Vector2.zero, Vector2.zero);
            RectTransform rect = stripe.rectTransform;
            rect.anchorMin = new Vector2(edgeAnchorX, MinAnchor);
            rect.anchorMax = new Vector2(edgeAnchorX, MaxAnchor);
            rect.pivot = new Vector2(edgeAnchorX, Half);
            rect.sizeDelta = new Vector2(width, 0f);

            // 帯の内側は、左の辺なら右向き、右の辺なら左向き。
            float inward = edgeAnchorX < Half ? Rightward : Leftward;
            rect.anchoredPosition = new Vector2(offsetFromEdge * inward, 0f);
            return stripe;
        }

        /// <summary>
        /// 遷移の途中なら、幕が開き切るまで待つ。遷移中でなければ(幕が無いとき、つまりシーンを単体で開いた場合も)すぐに終わる。
        /// 幕の裏で読み込まれた画面が、カウントダウンや入力の受付を、幕が開いてから始めるために使う。
        /// </summary>
        public static UniTask WaitUntilOpenedAsync(CancellationToken ct = default)
        {
            if (!IsAnyTransitioning) return UniTask.CompletedTask;

            return UniTask.WaitWhile(() => IsAnyTransitioning, PlayerLoopTiming.Update, ct);
        }

        /// <summary>
        /// 幕を閉じ、幕の裏で <paramref name="behindCurtainAsync"/>(シーンの読み込みなど)を行い、幕を開く。幕が開き切ったら終わる。
        /// 別の遷移の途中に呼ばれたら、途中の遷移を打ち切り(打ち切られた遷移は <see cref="OperationCanceledException"/> で抜け、残りの処理は行わない)、
        /// 幕を今の位置から引き継ぐ。
        /// </summary>
        public async UniTask PlayAsync(Func<CancellationToken, UniTask> behindCurtainAsync, CancellationToken ct = default)
        {
            using CancellationTokenSource transitionCts = destroyCancellationToken.CreateLinked(ct);

            // 新しい遷移を先に登録してから、途中の遷移を打ち切る(打ち切られた側が、幕に触らずに抜けられるように)。
            CancellationTokenSource previousCts = _transitionCts;
            _transitionCts = transitionCts;
            previousCts?.Cancel();

            bool hasOpened = false;
            try
            {
                await CloseAsync(transitionCts.Token);

                // 幕を閉じている間に打ち切られていたら、読み込みを始めない。
                transitionCts.Token.ThrowIfCancellationRequested();
                await behindCurtainAsync(transitionCts.Token);

                await WaitUntilFramesSettleAsync(transitionCts.Token);
                transitionCts.Token.ThrowIfCancellationRequested();
                await OpenAsync(transitionCts.Token);
                hasOpened = true;
            }
            finally
            {
                // 後から来た遷移に引き継いだ場合は、幕はその遷移に任せる。
                if (_transitionCts == transitionCts)
                {
                    _transitionCts = null;

                    // 失敗やキャンセルで抜けた場合も、幕が閉じたまま残らないよう開けておく(待たない)。
                    // このオブジェクトごと破棄された(アプリの終了など)ときは、何もしない。
                    if (!hasOpened && this != null)
                    {
                        MoveAsync(OpenedProgress, _settings.OpenSeconds, OpenEase, destroyCancellationToken).Forget();
                    }
                }
            }
        }

        private UniTask CloseAsync(CancellationToken ct)
        {
            // 閉じる音は、帯が覆う向きへ動き始めるときだけ鳴らす(開き切っている・開く途中から戻る)。
            // 閉じる途中・覆い切っている状態で遷移が引き継がれたときは、帯の動きが変わらないので鳴らし直さない。
            if (_progress > CoveredProgress) PlaySe(_settings.CloseSe);

            // 開き切っている(待機中)なら、今の画面の大きさと設定で帯を整えて、左の画面外から入れる。
            // 閉じる途中・開く途中(遷移が引き継がれた)なら、今の位置から覆う位置へ動かす(開く途中なら、帯が左へ戻って覆う)。
            if (_progress >= OpenedProgress)
            {
                RefreshLayout();
                SetProgress(EnteringProgress);
            }

            return MoveAsync(CoveredProgress, _settings.CloseSeconds, CloseEase, ct);
        }

        private UniTask OpenAsync(CancellationToken ct)
        {
            PlaySe(_settings.OpenSe);
            return MoveAsync(OpenedProgress, _settings.OpenSeconds, OpenEase, ct);
        }

        /// <summary>
        /// 効果音を、設定の大きさ(<see cref="Settings.SeVolume"/>)で鳴らす。空、または切断の一時停止中(<c>AudioListener.pause</c>)なら鳴らさない。
        /// 一時停止中に鳴らすと、音が止まった状態で始まり、一時停止が解けた瞬間(タイトルの読み込み後)に遅れて鳴るため。
        /// </summary>
        private void PlaySe(AudioClip clip)
        {
            if (clip == null || AudioListener.pause) return;

            SEManager.Instance.Play(clip, _settings.SeVolume);
        }

        /// <summary>
        /// シーンの読み込み直後は、新しいシーンの Awake / Start や最初の描画で、数フレームだけ重くなりやすい。
        /// そこで幕を開き始めると、1フレームで大きく時間が進んで、帯が一気に飛んで消えたように見える。
        /// フレームの時間が <see cref="SettledFrameSeconds"/> 以下のフレームが <see cref="RequiredSettledFrames"/> 回続くまで、幕を閉じたまま待つ
        /// (重い状態が続いても、待つのは最大 <see cref="MaxSettleWaitSeconds"/> 秒)。
        /// </summary>
        private static async UniTask WaitUntilFramesSettleAsync(CancellationToken ct)
        {
            int settledFrames = 0;
            float waitedSeconds = 0f;
            while (settledFrames < RequiredSettledFrames && waitedSeconds < MaxSettleWaitSeconds)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, ct);

                float frameSeconds = Time.unscaledDeltaTime;
                waitedSeconds += frameSeconds;
                settledFrames = frameSeconds <= SettledFrameSeconds ? settledFrames + 1 : 0;
            }
        }

        /// <summary>
        /// 帯を <paramref name="targetProgress"/> まで動かし、着くまで(または、別の動きに置き換えられるまで)待つ。
        /// <paramref name="secondsPerStep"/> は、端から端まで(進み具合 1 ぶん)動く秒数で、途中から動かすときは、残りの距離に比例して短くなる。
        /// 時間は <c>Time.timeScale</c> の影響を受けず、1フレームで進める時間は <see cref="MaxStepSeconds"/> まで
        /// (重いフレームがあっても帯が飛ばず、その分ゆっくり進む)。動き方(イージング)は DOTween の計算を使う。
        /// </summary>
        private async UniTask MoveAsync(float targetProgress, float secondsPerStep, Ease ease, CancellationToken ct)
        {
            int moveId = ++_moveId;
            float startProgress = _progress;
            float duration = Mathf.Abs(targetProgress - startProgress) * Mathf.Max(0f, secondsPerStep);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, ct);

                // 後から別の動き(遷移の引き継ぎ・失敗時に開ける動き)が始まったら、帯はそちらに任せる。
                if (moveId != _moveId) return;

                elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxStepSeconds);
                float rate = Mathf.Clamp01(elapsed / duration);
                SetProgress(DOVirtual.EasedValue(startProgress, targetProgress, rate, ease));
            }

            SetProgress(targetProgress);
        }

        /// <summary>
        /// 帯の位置を、進み具合で置く。0 = 左の画面外、1 = 画面全体を覆う、2 = 右の画面外(開き切った)。
        /// 開き切っている間は、Canvas ごと描かない。
        /// </summary>
        private void SetProgress(float progress)
        {
            _progress = progress;

            float x = progress <= CoveredProgress
                ? Mathf.LerpUnclamped(_enterX, CoveredX, progress - EnteringProgress)
                : Mathf.LerpUnclamped(CoveredX, _exitX, progress - CoveredProgress);
            _band.anchoredPosition = new Vector2(x, 0f);
            _canvas.enabled = progress < OpenedProgress;
        }

        /// <summary>
        /// 今の画面の大きさに合わせて、帯の大きさ・模様の敷き方・出入りする位置(左右の画面外)を決め直し、色と画像を設定から反映する。
        /// 帯は縦の辺を傾けた長方形なので、真ん中に来たときに画面の四隅まで覆い、横へ動く間も上下の端が画面に入らない大きさにする。
        /// </summary>
        private void RefreshLayout()
        {
            Vector2 screenSize = GetCanvasSize();
            float tiltRadians = BandTiltDegrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(tiltRadians);
            float sin = Mathf.Sin(tiltRadians);

            // 幅: 真ん中で画面の四隅まで覆う幅に、両端の縁の飾りが画面に入らないぶんを足す(覆っている間は、黄色の地だけが見える)。
            float bandWidth = screenSize.x * cos + screenSize.y * sin + (TrimWidth + OffscreenMargin) * BothSides;
            // 長さ: 帯が画面と重なっている間、帯の上下の端が画面に入らない長さ。
            float bandLength = bandWidth * Mathf.Tan(tiltRadians) + screenSize.y / cos + OffscreenMargin * BothSides;
            _band.sizeDelta = new Vector2(bandWidth, bandLength);

            // 模様は傾きを打ち消して敷くので、傾いた帯を囲む(画面に対してまっすぐな)四角の大きさにする。
            // タイルの大きさは、タイトル背景と同じく画面の幅から決める(正方形で並べるので、模様は歪まない)。
            Vector2 patternSize = new Vector2(bandWidth * cos + bandLength * sin, bandWidth * sin + bandLength * cos);
            _pattern.sizeDelta = patternSize;
            SetTiling(_stripes, patternSize, screenSize.x / StripeTilesAcrossScreen);
            SetTiling(_dots, patternSize, screenSize.x / DotTilesAcrossScreen);

            // 帯の中心から、画面の高さの範囲で、帯(とずらし影)がいちばん横へ張り出す距離。中心をこれより画面の外へ出せば、帯は映らない。
            float horizontalReach = (bandWidth + screenSize.y * sin) * Half / cos + ShadowOffset;
            _exitX = screenSize.x * Half + horizontalReach + OffscreenMargin;
            _enterX = -_exitX;

            ApplyStyle();
        }

        /// <summary>設定の色と画像を、帯の各部に反映する。</summary>
        private void ApplyStyle()
        {
            _body.color = _settings.BandColor;

            Color shadowColor = _settings.EdgeColor;
            shadowColor.a *= ShadowAlpha;
            _shadow.color = shadowColor;

            foreach (Image inkLine in _inkLines)
            {
                inkLine.color = _settings.EdgeColor;
            }

            PlayerColorPalette palette = _settings.Palette;
            for (int playerIndex = 0; playerIndex < RibbonCount; playerIndex++)
            {
                Color ribbonColor = palette != null ? palette.GetColor(playerIndex) : _settings.BandColor;
                _leadingRibbons[playerIndex].color = ribbonColor;
                _trailingRibbons[playerIndex].color = ribbonColor;
            }

            ApplyPatternLayer(_stripes, _settings.StripeTile, _settings.StripeColor);
            ApplyPatternLayer(_dots, _settings.DotTile, _settings.DotColor);
        }

        /// <summary>模様の1枚に、タイル画像と色を設定する。画像が無ければ、その模様は描かない。</summary>
        private static void ApplyPatternLayer(RawImage layer, Texture tile, Color color)
        {
            layer.texture = tile;
            layer.color = color;
            layer.enabled = tile != null;
        }

        /// <summary>模様のタイル画像を、1辺が <paramref name="tileSize"/> の正方形で、<paramref name="areaSize"/> の範囲に敷き詰める。</summary>
        private static void SetTiling(RawImage layer, Vector2 areaSize, float tileSize)
        {
            layer.uvRect = new Rect(0f, 0f, areaSize.x / tileSize, areaSize.y / tileSize);
        }

        /// <summary>Canvas の座標での画面の大きさ(CanvasScaler で拡大縮小した後の大きさ)。</summary>
        private Vector2 GetCanvasSize()
        {
            float scaleFactor = _canvas.scaleFactor > 0f ? _canvas.scaleFactor : DefaultScaleFactor;
            return new Vector2(Screen.width, Screen.height) / scaleFactor;
        }
    }
}
