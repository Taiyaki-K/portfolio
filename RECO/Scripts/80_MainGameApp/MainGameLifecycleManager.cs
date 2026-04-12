using UnityEngine;
using VContainer;
using VContainer.Unity;
using R3;

using RECO.GameState;
using RECO.Location;
using RECO.Character;

namespace RECO.MainGameApp
{
    /// <summary>
    /// アプリケーション（MainGameScene）の起動シーケンスを管理する。
    /// 各Modelの初期化責務をここで引き受ける。
    /// </summary>
    public class MainGameLifecycleManager : IPostStartable, System.IDisposable
    {
        // ==========================================
        // フィールド
        // ==========================================
        private readonly GameStateModel _gameStateModel;
        private readonly LocationModel _locationModel;
        private readonly CharacterMovementModel _playerMovementModel;
        private readonly GameBootSettings _settings;

        private DisposableBag _bag = new();

        // ==========================================
        // コンストラクタ (Inject)
        // ==========================================
        public MainGameLifecycleManager(
            GameStateModel gameStateModel,
            LocationModel locationModel,
            CharacterMovementModel playerMovementModel,
            GameBootSettings settings)
        {
            _gameStateModel = gameStateModel;
            _locationModel = locationModel;
            _playerMovementModel = playerMovementModel;
            _settings = settings;
        }

        // ==========================================
        // 起動処理
        // ==========================================
        void IPostStartable.PostStart()
        {
            InitializeGame();
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        private void InitializeGame()
        {
            Debug.Log($"[GameLifecycleManager] GameBootを実行します。");
            Debug.Log($"   > State:    {_settings.StartState}");
            Debug.Log($"   > Location: {_settings.StartLocation}");
            Debug.Log($"   > Position: {_settings.startSpawnPosition}");


            // 場所を決める
            _locationModel.SetLocation(_settings.StartLocation);

            // プレイヤーの位置調整
            _playerMovementModel.Warp(_settings.startSpawnPosition, Vector2.down);

            // 最後にゲームステートを遷移させて、各システムを稼働させる
            _gameStateModel.ResetState(_settings.StartState);
        }
    }
}