using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// タイトル画面のクレジット(外部アセットの表記など)の内容を保持するScriptableObject。
    /// 大見出し(タイトル)と、長文を入れられる本文の2つだけを持つ。
    /// 表示する側(<see cref="CreditPanel"/>)は、このアセットの内容をそのまま表示する。
    /// 表記を増やす・直すときは、このアセットをInspectorで編集するだけでよい(シーンやコードは触らない)。
    /// 本文が長くなっても、表示側がスクロールできる。
    /// 新しく作ると、最初から外部アセットの表記の例が入っている(<c>Create &gt; Party &gt; Credit Data</c>)。
    /// </summary>
    [CreateAssetMenu(fileName = "CreditData", menuName = "Party/Credit Data")]
    public sealed class CreditData : ScriptableObject
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string DefaultTitle = "外部アセット表記";
        private const string DefaultBody =
            "・3Dキャラ\n" +
            "・DOTween\n" +
            "・UniTask\n" +
            "・R3\n" +
            "・Alchemy\n" +
            "・Serializable Interface\n" +
            "・KanKikuchi Audio Manager\n" +
            "・BGM：魔王魂、あまちゃ、DOVA\n" +
            "・SE：効果音ラボ";

        private const int BodyMinLines = 8;
        private const int BodyMaxLines = 30;

        [SerializeField, Tooltip("クレジット画面の大見出し。")]
        private string _title = DefaultTitle;
        [SerializeField, TextArea(BodyMinLines, BodyMaxLines),
         Tooltip("本文。入力した改行は、そのまま改行として表示される。長くなった分は、表示側でスクロールして読める。" +
                 "TextMeshProのリッチテキスト(<b>太字</b>、<color=#E8453C>色</color>、<size=120%>大きさ</size> など)で飾ることもできる。")]
        private string _body = DefaultBody;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public string Title => _title;
        public string Body => _body;
    }
}
