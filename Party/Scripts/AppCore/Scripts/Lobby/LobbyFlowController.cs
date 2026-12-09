using UnityEngine;

using Cysharp.Threading.Tasks;
using R3;

namespace Party.AppCore
{
    /// <summary>
    /// Lobbyシーン内の画面遷移(Title→人数選択→コントローラー接続)を管理する。
    /// パネルの表示切り替えと、選択された必要人数の保持のみを責務とする。
    /// </summary>
    public sealed class LobbyFlowController : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private GameObject _titlePanel;
        [SerializeField] private GameObject _playerCountSelectPanel;
        [SerializeField] private GameObject _controllerConnectPanel;

        private ReactiveProperty<LobbyStep> _currentStep;
        private ReactiveProperty<int> _requiredPlayerCount;
        private bool _isStarting;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public ReadOnlyReactiveProperty<LobbyStep> CurrentStep => _currentStep;
        public ReadOnlyReactiveProperty<int> RequiredPlayerCount => _requiredPlayerCount;

        /// <summary>
        /// ゲームの開始(<see cref="StartGame"/>)を受け付けたあとか。
        /// 開始すると、シーン遷移の幕が閉じて Overview へ移るまでの間もこのシーンは動いているので、
        /// その間にコントローラーの割り当てや画面が変わらないよう、接続画面の入力はこれを見て止める。
        /// </summary>
        public bool IsStarting => _isStarting;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _currentStep = new ReactiveProperty<LobbyStep>(LobbyStep.Title).AddTo(this);
            _requiredPlayerCount = new ReactiveProperty<int>(PlayerCountRule.Min).AddTo(this);
        }

        private void Start()
        {
            _currentStep.Subscribe(ApplyStep).AddTo(this);
        }

        /// <summary>
        /// タイトル画面へ戻る(人数選択画面から呼ばれる)。
        /// </summary>
        public void GoToTitle()
        {
            _currentStep.Value = LobbyStep.Title;
        }

        /// <summary>
        /// 人数選択画面へ遷移する。
        /// </summary>
        public void GoToPlayerCountSelect()
        {
            _currentStep.Value = LobbyStep.PlayerCountSelect;
        }

        /// <summary>
        /// 指定した人数でコントローラー接続画面へ遷移する。
        /// </summary>
        public void GoToControllerConnect(int requiredPlayerCount)
        {
            _requiredPlayerCount.Value = requiredPlayerCount;
            _currentStep.Value = LobbyStep.ControllerConnect;
        }

        /// <summary>
        /// 全員の接続が完了した後、選択人数でゲームセッションを開始する(最初のOverviewへ遷移する)。
        /// 複数のプレイヤーが同時に押しても、セッションが二重に開始されないよう2回目以降は無視する。
        /// </summary>
        public void StartGame()
        {
            if (_isStarting) return;

            if (GameSession.Instance == null)
            {
                Debug.LogError("[LobbyFlowController] GameSession が存在しません。Lobbyシーンに GameSession を配置してください。");
                return;
            }

            _isStarting = true;
            GameSession.Instance.StartSessionAsync(_requiredPlayerCount.CurrentValue).Forget();
        }

        private void ApplyStep(LobbyStep step)
        {
            _titlePanel.SetActive(step == LobbyStep.Title);
            _playerCountSelectPanel.SetActive(step == LobbyStep.PlayerCountSelect);
            _controllerConnectPanel.SetActive(step == LobbyStep.ControllerConnect);

            // 「PRESS ANY BUTTON」の画面ではBGMを流さず、人数選択以降で流す。
            if (GameSession.Instance != null)
            {
                GameSession.Instance.SetTitleBgmActive(step != LobbyStep.Title);
            }
        }
    }
}
