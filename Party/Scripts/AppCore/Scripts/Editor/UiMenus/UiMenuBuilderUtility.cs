using TMPro;
using UnityEditor;
using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// UIの一式を作るエディタメニュー(<see cref="PlayerCountCardsMenu"/> など)が共通で使う部品。
    /// UiFeedbackの演出リストへの書き込みと、TextMeshProのテキスト作成をまとめている。
    /// </summary>
    internal static class UiMenuBuilderUtility
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        internal const string AppearList = "_appearEffects";
        internal const string IdleList = "_idleEffects";
        internal const string SelectList = "_selectEffects";
        internal const string DeselectList = "_deselectEffects";
        internal const string SubmitList = "_submitEffects";

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// UiFeedbackの演出リスト(<c>_appearEffects</c> など)に演出を1つ追加し、その要素を返す。
        /// 追加した演出のフィールドは、返された要素の <c>FindPropertyRelative</c> で調整し、最後に呼び出し側が
        /// <c>ApplyModifiedPropertiesWithoutUndo</c> を呼ぶ。
        /// </summary>
        internal static SerializedProperty AddEffect(SerializedObject serializedFeedback, string listName, IUiFeedbackEffect effect)
        {
            SerializedProperty list = serializedFeedback.FindProperty(listName);
            int index = list.arraySize;
            list.arraySize = index + 1;
            list.GetArrayElementAtIndex(index).managedReferenceValue = effect;

            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();
            serializedFeedback.Update();
            return serializedFeedback.FindProperty(listName).GetArrayElementAtIndex(index);
        }

        /// <summary>
        /// 指定した位置・大きさ・フォントのTextMeshProテキストを、<paramref name="parent"/> の子として作る(太字・中央揃え)。
        /// </summary>
        internal static TextMeshProUGUI CreateText(
            Transform parent, string objectName, string text, float fontSize,
            Vector2 position, Vector2 size, TMP_FontAsset font, Color color)
        {
            GameObject textObject = new(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            TextMeshProUGUI label = textObject.GetComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>
        /// プロジェクト内から <see cref="PlayerColorPalette"/> のアセットを1つ探して返す(複数ある場合は最初に見つかったもの)。
        /// 見つからなければnull。
        /// </summary>
        internal static PlayerColorPalette FindPalette()
        {
            string[] guids = AssetDatabase.FindAssets("t:PlayerColorPalette");
            if (guids.Length == 0) return null;

            return AssetDatabase.LoadAssetAtPath<PlayerColorPalette>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        /// <summary>
        /// 色を指定した割合だけ黒に近づける。ストライプ柄の濃い側の色など、ベースの色から少し暗い色を作るのに使う
        /// (エディタでの一括生成専用。実行時の色計算は行わない)。
        /// </summary>
        internal static Color Darken(Color color, float amount)
        {
            return new Color(color.r * (1f - amount), color.g * (1f - amount), color.b * (1f - amount), color.a);
        }
    }
}
