using R3;

using RECO.Core;

namespace RECO.Menu
{
    public interface IMenuCanvasView
    {
        /// <summary>
        /// メニュー全体の表示/非表示
        /// </summary>
        void SetVisible(bool isVisible);

        /// <summary>
        /// 指定されたタイプのパネルだけを表示し、他を隠す
        /// </summary>
        void UpdatePanel(MenuType currentType);

        /// <summary>
        /// 「〇〇画面を開きたい」という要求（ボタン押下など）
        /// </summary>
        Observable<MenuType> OnRequestOpen { get; }

        /// <summary>
        /// 「戻る」という要求（戻るボタン、キャンセルキーなど）
        /// </summary>
        Observable<Unit> OnRequestBack { get; }
    }
}
