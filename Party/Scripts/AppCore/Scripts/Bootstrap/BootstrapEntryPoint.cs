using System.Threading;

using UnityEngine;

using Cysharp.Threading.Tasks;

namespace Party.AppCore
{
    /// <summary>
    /// Bootstrapシーン(常にBuild Settingsの最初のシーン)から、実際にゲームを始めるシーンへ橋渡しする。
    /// 通常はTitle(Lobby)へ遷移するが、Editor上でテストランチャーからPlayを開始した場合は、
    /// 指定されたミニゲームのOverviewまたは本編へ直接遷移する。
    /// 遷移はすべて <see cref="GameSession"/> を通す(シーンに合わせたBGMの切り替えを、GameSessionに集約するため)。
    /// あわせて、起動時にフレームレートを設定し、ビルドでは画面の解像度を1920×1080の全画面に固定する。
    /// </summary>
    public sealed class BootstrapEntryPoint : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const int DefaultTargetFrameRate = 60;
        // ゲームの画面は、この解像度(16:9)を前提に作っている。
        private const int FixedScreenWidth = 1920;
        private const int FixedScreenHeight = 1080;

        [SerializeField, Tooltip("全シーン共通の目標フレームレート。QualitySettings の V Sync Count が 0 のときに効く(V Syncが有効だとそちらが優先される)。")]
        private int _targetFrameRate = DefaultTargetFrameRate;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            Application.targetFrameRate = _targetFrameRate;
            ApplyFixedResolution();
        }

        /// <summary>
        /// ビルドでは、起動のたびに、全画面のまま1920×1080で描画させる。画面全体に拡大して表示し(4Kなら縦横2倍)、
        /// 16:9でない画面では、余った所が黒い帯になる(画面の端のUIが見切れない)。
        /// Player Settings の既定値だけに頼らないのは、Unityが前回の解像度の設定をPCに保存していて、
        /// ディスプレイの解像度のまま描画されることがあるため。Editor の Game ビューには手を加えない。
        /// </summary>
        private static void ApplyFixedResolution()
        {
            if (Application.isEditor) return;

            Screen.SetResolution(FixedScreenWidth, FixedScreenHeight, FullScreenMode.FullScreenWindow);
        }

        private void Start()
        {
            // このオブジェクトはTitleなどへ遷移すると破棄される。その寿命トークン(destroyCancellationToken)を渡すと、
            // 遷移が完了した瞬間にキャンセルされ、GameSession側の遷移後の処理(BGMの切り替えなど)が実行されなくなる。
            // 遷移はGameSession(常駐)の寿命に任せるため、トークンは渡さない。
            EnterAsync().Forget();
        }

        private async UniTaskVoid EnterAsync(CancellationToken ct = default)
        {
#if UNITY_EDITOR
            if (TestLaunchSelection.TryConsumePending(
                    out MiniGameDefinition miniGame, out TestEntryPoint entryPoint, out int playerCount,
                    out TestInputSource inputSource, out TestKeyboardLayout keyboardLayout))
            {
                await EnterTestModeAsync(miniGame, entryPoint, playerCount, inputSource, keyboardLayout, ct);
                return;
            }
#endif
            await GameSession.Instance.ReturnToTitleAsync(ct);
        }

#if UNITY_EDITOR
        private async UniTask EnterTestModeAsync(
            MiniGameDefinition miniGame, TestEntryPoint entryPoint, int playerCount,
            TestInputSource inputSource, TestKeyboardLayout keyboardLayout, CancellationToken ct)
        {
            if (inputSource == TestInputSource.AllControllers)
            {
                // Bootstrapシーンのまま接続画面を出し、全員の割り当てが終わってから、選んだ開始地点へ進む。
                await TestControllerConnectView.RunAsync(playerCount, TestLaunchSelection.ReuseLastControllers, ct);
            }
            else
            {
                PlayerAgentRepository.Instance.AssignTestKeyboardPlayers(playerCount, keyboardLayout);
            }

            if (entryPoint == TestEntryPoint.Overview)
            {
                await GameSession.Instance.EnterStandaloneOverviewTestAsync(miniGame, playerCount, ct);
            }
            else
            {
                await GameSession.Instance.EnterStandaloneMiniGameTestAsync(miniGame, playerCount, ct);
            }
        }
#endif
    }
}
