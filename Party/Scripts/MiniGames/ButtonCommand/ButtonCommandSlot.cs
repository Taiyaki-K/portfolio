using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;

using Party.AppCore;

namespace Party.ButtonCommand
{
    /// <summary>
    /// お題の1つぶんの表示。ボタン4つを、Overview の操作の図(<see cref="ControllerGuide"/>)と同じひし形に並べ、押すボタンだけを光らせる
    /// (光っているボタンは白、それ以外は薄い白。操作の図と同じ見え方)。
    /// 押し終えたら、ひし形を薄くして、緑のチェックを重ねる。
    /// </summary>
    public sealed class ButtonCommandSlot
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DoneAlpha = 0.3f;
        private const float NormalAlpha = 1f;
        // ボタンの丸の中心の、ひし形の中心からの距離。
        private const float ButtonOffset = 40f;
        // チェックは、L字に組んだ2本の棒を45度回して作る(共通フォントに「✓」が無いため)。
        private const float CheckAngle = 45f;
        private const float CheckShortArm = 38f;
        private const float CheckLongArm = 76f;
        private const float CheckThickness = 16f;
        // チェックのふち(黒)の太さ。
        private const float CheckOutlineWidth = 4f;
        private const float PunchStrength = 0.3f;
        private const float PunchSeconds = 0.25f;
        private const int PunchVibrato = 6;
        private const float PunchElasticity = 0.5f;
        private const float Half = 0.5f;

        // ボタンの並び(上・右・下・左)と、それぞれの、ひし形の中心から見た向き。
        private static readonly ControllerInput[] Buttons =
        {
            ControllerInput.ButtonUp, ControllerInput.ButtonRight, ControllerInput.ButtonDown, ControllerInput.ButtonLeft,
        };
        private static readonly Vector2[] ButtonDirections = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
        private static readonly Vector2 BodySize = new(140f, 140f);
        private static readonly Vector2 ButtonSize = new(44f, 44f);
        private static readonly Color LitColor = Color.white;
        private static readonly Color UnlitColor = new(1f, 1f, 1f, 0.22f);
        private static readonly Color CheckColor = new Color32(0x5C, 0xE0, 0x6A, 0xFF);
        private static readonly Color CheckOutlineColor = new(0f, 0f, 0f, 0.7f);

        private readonly RectTransform _root;
        private readonly CanvasGroup _bodyGroup;
        private readonly Image[] _buttonImages;
        private readonly RectTransform _check;
        private Tween _checkPunchTween;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>このひし形の、親(お題の並び)の中での位置。次に押す場所の枠を合わせるのに使う。</summary>
        public Vector2 Position => _root.anchoredPosition;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>ひし形を組み立てる。最初は、どのボタンも光っていない状態。</summary>
        /// <param name="parent">お題の並び。</param>
        /// <param name="slotIndex">左から何番目か(0始まり)。オブジェクト名にだけ使う。</param>
        /// <param name="position">親の中での位置。</param>
        /// <param name="bodyColor">ひし形の地の色。不透明にする(奥にある次に押す場所の枠が透けて、枠ではなく塗りつぶしに見えないように)。</param>
        /// <param name="buttonSprite">ボタンの丸の画像。null なら四角になる。</param>
        public ButtonCommandSlot(Transform parent, int slotIndex, Vector2 position, Color bodyColor, Sprite buttonSprite)
        {
            _root = ButtonCommandUiFactory.CreateRect($"Slot_{slotIndex}", parent, BodySize, position);

            Image body = ButtonCommandUiFactory.CreateImage("Body", _root, null, bodyColor, BodySize, Vector2.zero);
            _bodyGroup = body.gameObject.AddComponent<CanvasGroup>();
            _bodyGroup.interactable = false;
            _bodyGroup.blocksRaycasts = false;

            _buttonImages = new Image[Buttons.Length];
            for (int i = 0; i < Buttons.Length; i++)
            {
                _buttonImages[i] = ButtonCommandUiFactory.CreateImage(
                    Buttons[i].ToString(), body.transform, buttonSprite, UnlitColor, ButtonSize, ButtonDirections[i] * ButtonOffset);
            }

            _check = CreateCheck(_root);

            ShowBlank();
            SetDone(false);
        }

        /// <summary><paramref name="button"/> だけを光らせる。</summary>
        public void ShowButton(ControllerInput button)
        {
            for (int i = 0; i < Buttons.Length; i++)
            {
                _buttonImages[i].color = Buttons[i] == button ? LitColor : UnlitColor;
            }
        }

        /// <summary>どのボタンも光らせない(お題を出す前)。</summary>
        public void ShowBlank()
        {
            for (int i = 0; i < _buttonImages.Length; i++)
            {
                _buttonImages[i].color = UnlitColor;
            }
        }

        /// <summary>押し終えたら、ひし形を薄くしてチェックを重ねる。false なら元に戻す。</summary>
        public void SetDone(bool isDone)
        {
            _bodyGroup.alpha = isDone ? DoneAlpha : NormalAlpha;
            _check.gameObject.SetActive(isDone);
        }

        /// <summary>チェックを「ぽよん」と弾ませる。前の弾みが残っていたら、元の大きさに戻してから始める。</summary>
        public void PunchCheck()
        {
            if (_checkPunchTween != null && _checkPunchTween.IsActive()) _checkPunchTween.Complete();

            _checkPunchTween = _check
                .DOPunchScale(Vector3.one * PunchStrength, PunchSeconds, PunchVibrato, PunchElasticity)
                .SetLink(_check.gameObject);
        }

        /// <summary>
        /// チェック(✓)を作る。2本の棒をL字に組み(短い棒は上へ、長い棒は右へ)、45度回すと「✓」の形になる。
        /// 先に太い黒で描いて、その上に緑を重ね、ふちどりにする。
        /// </summary>
        private static RectTransform CreateCheck(Transform parent)
        {
            float angleRadians = CheckAngle * Mathf.Deg2Rad;
            // 回したあとの形の中心が、ひし形の中心に来るように、2本の棒のつなぎ目(✓のいちばん下)の位置を決める。
            Vector2 jointPosition = new(
                -(CheckLongArm - CheckShortArm) * Mathf.Cos(angleRadians) * Half,
                -CheckLongArm * Mathf.Sin(angleRadians) * Half);

            RectTransform check = ButtonCommandUiFactory.CreateRect("Check", parent, Vector2.zero, jointPosition);
            check.localRotation = Quaternion.Euler(0f, 0f, CheckAngle);

            CreateCheckShape(
                "Outline", check,
                CheckShortArm + CheckOutlineWidth, CheckLongArm + CheckOutlineWidth, CheckThickness + CheckOutlineWidth + CheckOutlineWidth,
                CheckOutlineColor);
            CreateCheckShape("Fill", check, CheckShortArm, CheckLongArm, CheckThickness, CheckColor);
            return check;
        }

        /// <summary>
        /// L字を1つ作る。つなぎ目が親の原点に来る。
        /// つなぎ目の角は、どちらの棒も太さの半分だけ反対側へはみ出させて埋める。
        /// </summary>
        private static void CreateCheckShape(string objectName, Transform parent, float shortArm, float longArm, float thickness, Color color)
        {
            RectTransform shape = ButtonCommandUiFactory.CreateRect(objectName, parent, Vector2.zero, Vector2.zero);
            float halfThickness = thickness * Half;

            ButtonCommandUiFactory.CreateImage(
                "ShortBar", shape, null, color,
                new Vector2(thickness, shortArm + halfThickness), new Vector2(0f, (shortArm - halfThickness) * Half));
            ButtonCommandUiFactory.CreateImage(
                "LongBar", shape, null, color,
                new Vector2(longArm + halfThickness, thickness), new Vector2((longArm - halfThickness) * Half, 0f));
        }
    }
}
