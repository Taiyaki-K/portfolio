using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

using static Party.AppCore.UiMenuBuilderUtility;

namespace Party.AppCore
{
    /// <summary>
    /// メニュー「GameObject &gt; UI &gt; Party &gt; Game Start Banner」で、全員接続完了時に画面を覆う
    /// 「GAME START!」の斜めリボンをワンクリックで作る。<see cref="PlayerJoinBackground._gameStartLabel"/> へ
    /// この生成物のルートを割り当てれば、全員そろった瞬間に自動で表示される(<see cref="PlayerJoinBackground"/>は
    /// <c>SetActive</c>を呼ぶだけなので、階層がどこにあっても動く)。
    /// <b>常に新しいシーンルートの Canvas(Screen Space - Overlay)として作る</b>(選択中のオブジェクトの子にはしない)。
    /// 理由: Lobbyの3Dキャラクターは、既存のUI(Screen Space - Cameraで、キャラより奥に来るよう距離を調整済み)より
    /// 手前に描画される。GAME START!はキャラクターも覆い隠したいので、既存のCanvasの中(=キャラより奥)に置いても
    /// 前面に出せない。Overlayは常に画面の最前面に描画されるため、距離の調整なしで確実に最前面にできる
    /// (Canvasは入れ子にすると自身のRenderModeが無視されるため、シーンルートに独立したCanvasとして作る必要がある)。
    /// リボンの画像(<c>Sprites/Menu/GameStartRibbon.png</c>)は、水平な状態のゆるい弧として作ってあり、
    /// 実際の斜め角度は、このメニューが作る<c>GameStartBanner</c>ルートの回転(<see cref="RectTransform.localRotation"/>)で
    /// 付けている。角度を変えたいときは、Inspectorでこの回転値を変えるだけでよい(画像の作り直しは不要)。
    /// 登場演出(<see cref="UiFeedback"/>)は<c>GameStartBanner</c>ではなく、その子の<c>Content</c>に付けている。
    /// <c>Content</c>のPivotを下端(Y=0)にしたうえで<see cref="StretchInEffect"/>で縦方向だけを0→1に広げることで、
    /// 「下から生えるように伸びる」見た目を作っている(<c>GameStartBanner</c>自体は斜めの回転だけを担当する)。
    /// </summary>
    public static class GameStartBannerMenu
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string MenuPath = "GameObject/UI/Party/Game Start Banner";
        private const int MenuPriority = 14;

        private const string RibbonSpritePath = "Assets/_Project/AppCore/Sprites/Menu/GameStartRibbon.png";
        private const string LabelFontPath = "Assets/_Project/CommonAssets/Fonts/ForDevelopment_NotoSansJP-Medium SDF.asset";

        private const string BannerText = "GAME START!";

        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const int OverlaySortingOrder = 200;

        private const float RibbonWidth = 1500f;
        private const float RibbonHeight = 387.5f; // GameStartRibbon.pngの縦横比(2400:620)を保つ高さ。
        private const float BannerRotationDegrees = 28f;

        // Content(登場演出の対象)は、リボンの表示サイズにおおむね合わせた大きさにする。
        // PivotをY=0(下端)にするため、中身(Ribbon/Label/Shadow)のY位置は、Contentの中心に来るよう
        // ContentHeight/2だけ上へずらして配置する(Pivotが中心のままだったときと同じ見た目になるように)。
        private const float ContentWidth = RibbonWidth;
        private const float ContentHeight = RibbonHeight;
        private const float StretchInDuration = 0.45f;

        private const float LabelFontSize = 90f;
        private const float LabelWidth = 1300f;
        private const float LabelHeight = 200f;
        // リボンの芯は二次ベジェで上へ膨らませてある(generate-gamestart-ribbon.ps1のbow=85、
        // 画像2400x620に対する表示サイズ1500x387.5の縮尺=0.625を掛けると約53)。文字は膨らみの頂点付近に
        // 合わせたいので、画像そのままの中央(0)より少し上へずらす。
        private const float LabelYOffset = -30f;
        private const float LabelShadowOffsetX = 6f;
        private const float LabelShadowOffsetY = -8f;
        private const int LabelShadowAlpha = 140;

        private static readonly Color InkColor = new Color32(0x22, 0x20, 0x3A, 0xFF);

        private const float PunchStrength = 0.06f;
        private const float PunchDuration = 0.35f;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [MenuItem(MenuPath, false, MenuPriority)]
        private static void Create(MenuCommand menuCommand)
        {
            Sprite ribbonSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RibbonSpritePath);
            if (ribbonSprite == null)
            {
                Debug.LogError($"[GameStartBannerMenu] {RibbonSpritePath} が見つかりません(まだ取り込まれていない可能性があります。Projectウィンドウで再取り込みしてください)。");
                return;
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LabelFontPath);

            GameObject canvasObject = CreateOverlayCanvas();
            GameObject banner = CreateBanner(canvasObject.transform, ribbonSprite, font);

            Selection.activeGameObject = banner;
            Debug.Log("[GameStartBannerMenu] 作成しました。PlayerJoinBackground の _gameStartLabel に、この GameStartBanner を割り当ててください" +
                      "(_centerLine は役割が重なるので未設定のままでよい)。斜めの角度は GameStartBanner の Rotation Z で調整できます。", banner);
        }

        /// <summary>
        /// 常に新しいシーンルートのCanvas(Screen Space - Overlay)を作る。既存のCanvasの子にはしない
        /// (入れ子のCanvasは自身のRenderModeが無視されるため)。
        /// </summary>
        private static GameObject CreateOverlayCanvas()
        {
            GameObject canvasObject = new("GameStartBannerCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Create Game Start Banner Canvas");

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = OverlaySortingOrder;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);

            return canvasObject;
        }

        private static GameObject CreateBanner(Transform parent, Sprite ribbonSprite, TMP_FontAsset font)
        {
            GameObject banner = new("GameStartBanner", typeof(RectTransform));
            banner.transform.SetParent(parent, false);
            RectTransform bannerRect = banner.GetComponent<RectTransform>();
            bannerRect.anchoredPosition = Vector2.zero;
            bannerRect.sizeDelta = new Vector2(ReferenceWidth, ReferenceHeight);
            bannerRect.localRotation = Quaternion.Euler(0f, 0f, BannerRotationDegrees);

            // Contentは登場演出(下から伸びる)の対象。Pivotを下端にするので、中身は半分の高さぶん上へずらして置く。
            GameObject content = new("Content", typeof(RectTransform));
            content.transform.SetParent(banner.transform, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.sizeDelta = new Vector2(ContentWidth, ContentHeight);
            contentRect.pivot = new Vector2(0.5f, 0f);
            contentRect.anchoredPosition = new Vector2(0f, ContentHeight / 2f);

            GameObject ribbon = new("Ribbon", typeof(RectTransform), typeof(Image));
            ribbon.transform.SetParent(content.transform, false);
            RectTransform ribbonRect = ribbon.GetComponent<RectTransform>();
            ribbonRect.sizeDelta = new Vector2(RibbonWidth, RibbonHeight);
            ribbonRect.anchoredPosition = new Vector2(0f, ContentHeight / 2f);
            Image ribbonImage = ribbon.GetComponent<Image>();
            ribbonImage.sprite = ribbonSprite;
            ribbonImage.raycastTarget = false;

            Color shadowColor = InkColor;
            shadowColor.a = LabelShadowAlpha / 255f;
            TextMeshProUGUI shadowLabel = CreateText(content.transform, "Shadow", BannerText, LabelFontSize,
                new Vector2(LabelShadowOffsetX, LabelYOffset + LabelShadowOffsetY + ContentHeight / 2f), new Vector2(LabelWidth, LabelHeight), font, shadowColor);
            shadowLabel.raycastTarget = false;

            TextMeshProUGUI label = CreateText(content.transform, "Label", BannerText, LabelFontSize,
                new Vector2(0f, LabelYOffset + ContentHeight / 2f), new Vector2(LabelWidth, LabelHeight), font, InkColor);
            label.raycastTarget = false;

            ConfigureFeedback(content);

            banner.SetActive(false);
            return banner;
        }

        /// <summary>
        /// 登場演出。下から伸びて(<see cref="StretchInEffect"/>)、伸びきったところで少し弾む(<see cref="PunchScaleEffect"/>)。
        /// <see cref="PlayerJoinBackground"/>は親の<c>GameStartBanner</c>を<c>SetActive</c>するだけだが、
        /// 子である<c>Content</c>もその瞬間に一緒に有効化されるため、ここに付けたUiFeedbackのAppearも正しく再生される。
        /// </summary>
        private static void ConfigureFeedback(GameObject content)
        {
            UiFeedback feedback = content.AddComponent<UiFeedback>();
            SerializedObject serializedFeedback = new(feedback);

            SerializedProperty stretch = AddEffect(serializedFeedback, AppearList, new StretchInEffect());
            stretch.FindPropertyRelative("_duration").floatValue = StretchInDuration;

            SerializedProperty punch = AddEffect(serializedFeedback, AppearList, new PunchScaleEffect());
            punch.FindPropertyRelative("_strength").floatValue = PunchStrength;
            punch.FindPropertyRelative("_duration").floatValue = PunchDuration;
            punch.FindPropertyRelative("_delay").floatValue = StretchInDuration;

            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
