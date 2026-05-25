using UnityEngine;
using UnityEngine.UI;
using Sirenix.OdinInspector;

namespace RECO.Menu
{
    [RequireComponent(typeof(Button))] // Buttonコンポーネントを必須にする
    public class MenuTransitionButton : MonoBehaviour
    {
        [Title("Settings")]
        [SerializeField] private MenuCanvasView _canvasView;

        [SerializeField] private MenuType _targetMenu;

        private void Awake()
        {
            // ゲーム開始時に、自分自身のButtonコンポーネントを取得し、
            // クリックされたらCanvasViewにEnumを渡すように自動設定する
            GetComponent<Button>().onClick.AddListener(() =>
            {
                _canvasView.RequestOpen(_targetMenu);
            });
        }
    }
}