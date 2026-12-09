using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// メニュー「GameObject &gt; UI &gt; Party &gt; Text Backdrop」で、選んだオブジェクトと、その子孫にあるすべての文字(TextMeshPro)の後ろに、
    /// 半透明のカプセルの下地(<see cref="TextBackdrop"/>)を敷く。下地は、文字と同じ親の、文字のすぐ上(先)の兄弟として作る。
    /// 下地の色は、文字の色で決める。明るい文字(白など)には濃紺、暗い文字(濃紺など)にはクリーム色(明るい文字に明るい地を敷いても、読みやすくならないため)。
    /// 高さと左右の余白は、文字の大きさ(Auto Size なら最大の大きさ)から決める。作った後の色・透明度は、下地の Image の Color で変えられる。
    /// もう下地がある文字は、作り直さずに、画像・色・大きさの設定だけを掛け直す。
    /// Prefab の中の文字に敷くときは、Prefab を開いて(Prefab Mode)から実行する(シーン上の Prefab に実行すると、そのシーンだけの変更になる)。
    /// </summary>
    public static class TextBackdropMenu
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string MenuPath = "GameObject/UI/Party/Text Backdrop";
        private const int MenuPriority = 17;
        private const string UndoName = "Add Text Backdrop";

        private const string CapsuleSpritePath = "Assets/_Project/AppCore/Sprites/Menu/TextCapsule.png";
        private const string BackdropNameSuffix = "Backdrop";
        private const string LabelField = "_label";
        private const string HorizontalPaddingField = "_horizontalPadding";
        private const string HeightField = "_height";

        // 文字の大きさに対する、下地の高さと、左右の余白(片側)の割合。
        private const float HeightPerFontSize = 1.3f;
        private const float PaddingPerFontSize = 0.45f;

        // 文字の色の明るさ(0〜1)が、これ以上なら「明るい文字」として、濃紺の下地を敷く。
        private const float LightTextLuminance = 0.5f;
        private const float RedLuminanceWeight = 0.2126f;
        private const float GreenLuminanceWeight = 0.7152f;
        private const float BlueLuminanceWeight = 0.0722f;

        private static readonly Color DarkBackdropColor = new Color32(0x22, 0x20, 0x3A, 0xB3);
        private static readonly Color LightBackdropColor = new Color32(0xFF, 0xF4, 0xD6, 0xD9);

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [MenuItem(MenuPath, false, MenuPriority)]
        private static void AddBackdrops(MenuCommand menuCommand)
        {
            // Hierarchy の右クリックで複数を選んだときは、選んだ1つずつに呼ばれる(context に1つずつ入る)。
            // 上のメニューバーから呼んだときは context が空なので、選択中のすべてに行う。
            GameObject[] targets = menuCommand.context is GameObject context ? new[] { context } : Selection.gameObjects;
            if (targets.Length == 0)
            {
                Debug.LogWarning("[TextBackdropMenu] オブジェクトが選ばれていません。下地を敷きたい文字(またはその親)を選んでから実行してください。");
                return;
            }

            Sprite capsuleSprite = LoadCapsuleSprite();
            if (capsuleSprite == null) return;

            Undo.SetCurrentGroupName(UndoName);
            int undoGroup = Undo.GetCurrentGroup();

            int count = 0;
            foreach (GameObject target in targets)
            {
                foreach (TMP_Text label in target.GetComponentsInChildren<TMP_Text>(true))
                {
                    Attach(label, capsuleSprite);
                    count++;
                }
            }

            Undo.CollapseUndoOperations(undoGroup);
            Debug.Log($"[TextBackdropMenu] {count}個の文字の後ろに、下地を敷きました。シーン(Prefab なら Prefab)を保存してください。");
        }

        /// <summary>
        /// カプセルの画像を読み込む。9分割のボーダーが付いていなければ(<see cref="UiSpriteImporter"/> より先に取り込まれたときなど)、
        /// 取り込み直してから読み込む。
        /// </summary>
        private static Sprite LoadCapsuleSprite()
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CapsuleSpritePath);
            if (sprite != null && sprite.border == Vector4.zero)
            {
                AssetDatabase.ImportAsset(CapsuleSpritePath, ImportAssetOptions.ForceUpdate);
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CapsuleSpritePath);
            }

            if (sprite == null)
            {
                Debug.LogError($"[TextBackdropMenu] {CapsuleSpritePath} が見つかりません(まだ取り込まれていない可能性があります。Projectウィンドウで再取り込みしてください)。");
                return null;
            }

            if (sprite.border == Vector4.zero)
            {
                Debug.LogWarning($"[TextBackdropMenu] {CapsuleSpritePath} に9分割のボーダーが付いていません。下地の両端がゆがみます。UiSpriteImporter を確認してください。");
            }

            return sprite;
        }

        private static void Attach(TMP_Text label, Sprite capsuleSprite)
        {
            TextBackdrop backdrop = FindExistingBackdrop(label);
            if (backdrop == null)
            {
                backdrop = CreateBackdrop(label);
            }

            Image image = backdrop.GetComponent<Image>();
            Undo.RecordObject(image, UndoName);
            image.sprite = capsuleSprite;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.raycastTarget = false;
            image.color = IsLightText(label) ? DarkBackdropColor : LightBackdropColor;

            float fontSize = label.enableAutoSizing ? label.fontSizeMax : label.fontSize;
            SerializedObject serializedBackdrop = new(backdrop);
            serializedBackdrop.FindProperty(LabelField).objectReferenceValue = label;
            serializedBackdrop.FindProperty(HorizontalPaddingField).floatValue = fontSize * PaddingPerFontSize;
            serializedBackdrop.FindProperty(HeightField).floatValue = fontSize * HeightPerFontSize;
            serializedBackdrop.ApplyModifiedProperties();

            Undo.RecordObject(backdrop.transform, UndoName);
            backdrop.Fit();
        }

        /// <summary>この文字の下地が、もう同じ親の中にあれば返す。無ければnull。</summary>
        private static TextBackdrop FindExistingBackdrop(TMP_Text label)
        {
            Transform parent = label.transform.parent;
            if (parent == null) return null;

            foreach (Transform sibling in parent)
            {
                TextBackdrop backdrop = sibling.GetComponent<TextBackdrop>();
                if (backdrop != null && backdrop.Label == label) return backdrop;
            }

            return null;
        }

        /// <summary>文字と同じ親の、文字のすぐ上(先)に、下地のオブジェクトを作る(文字より奥に描かれるように)。</summary>
        private static TextBackdrop CreateBackdrop(TMP_Text label)
        {
            Transform labelTransform = label.transform;
            GameObject backdropObject = new(label.name + BackdropNameSuffix, typeof(RectTransform), typeof(Image), typeof(TextBackdrop));
            Undo.RegisterCreatedObjectUndo(backdropObject, UndoName);
            backdropObject.layer = label.gameObject.layer;
            backdropObject.transform.SetParent(labelTransform.parent, false);
            backdropObject.transform.SetSiblingIndex(labelTransform.GetSiblingIndex());
            return backdropObject.GetComponent<TextBackdrop>();
        }

        private static bool IsLightText(TMP_Text label)
        {
            Color color = label.color;
            float luminance = color.r * RedLuminanceWeight + color.g * GreenLuminanceWeight + color.b * BlueLuminanceWeight;
            return luminance >= LightTextLuminance;
        }
    }
}
