// 各パネル（TopMenuPanel, MapPanel...）にアタッチする

using UnityEngine;

using RECO.Core;

namespace RECO.Menu
{
    public class MenuPanel : MonoBehaviour
    {
        [SerializeField] private MenuType _myType;

        /// <summary>
        /// 引数のTypeが自分のTypeと同じならアクティブ化、違うなら非アクティブ化する
        /// </summary>
        /// <param name="currentType"></param>
        public void OnMenuChanged(MenuType currentType)
        {
            bool isActive = (currentType == _myType);

            if (gameObject.activeSelf != isActive)
            {
                gameObject.SetActive(isActive);
            }
        }
    }
}
