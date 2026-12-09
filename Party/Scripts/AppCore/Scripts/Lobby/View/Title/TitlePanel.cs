using System;
using System.Threading;

using UnityEngine;
using UnityEngine.InputSystem;

using Cysharp.Threading.Tasks;
using R3;

namespace Party.AppCore
{
    /// <summary>
    /// タイトル画面。「PRESS ANY BUTTON」の状態で、どのデバイスの何のボタンが押されても人数選択画面へ遷移する
    /// (コントローラーのボタン、キーボードのキー、マウスのクリックのいずれでもよい)。
    /// 押された瞬間に決定演出(<see cref="UiFeedback"/> の Submit)を再生し、その演出を見せる短い待ちを置いてから遷移する。
    /// この待ちは、同じ押下が次の画面の入力として二重に拾われるのを避ける役割も兼ねる。
    /// パネルが有効になった直後は、押しっぱなしのボタンがそのまま入力として拾われないよう、
    /// すべてのボタンが離されるまで待ってから入力を受け付け始める(人数選択画面の「戻る」でここへ来たときなど)。
    /// シーン遷移でここへ来たとき(起動直後・FinalResultやEscからの復帰)は、幕が開き切ってから受け付け始める。
    /// 「PRESS ANY BUTTON」の文字の点滅は、そのTextに <see cref="UiFeedback"/> を付けて Idle に <see cref="BlinkEffect"/> を登録すれば作れる。
    /// パネルが有効な間だけ入力を待ち受ける(<see cref="LobbyFlowController"/> がパネルごと有効/無効を切り替える)。
    /// クレジット(外部アセットの表記)の表示にも対応する。「どのボタンでも遷移」の例外として、
    /// 画面上のクレジットボタンをマウスでクリックするか、上ボタン(ButtonUp)を押すと、遷移せずにクレジットを開く。
    /// クレジット(<see cref="CreditPanel"/>)の表示中は、どのボタンを押してもクレジットを閉じるだけで、遷移はしない
    /// (ただし、マウスでパネルの中を押したときは、スクロールバーのドラッグなどのために閉じない。パネルの外のクリックで閉じる)。
    /// 「どのボタンでも」を1か所で判定しているため、クレジットの開閉も同じ入力処理の中で振り分けている
    /// (UIのButtonのクリックは、離した瞬間に反応するので、押した瞬間に反応する遷移の方が先に走ってしまう)。
    /// 【運営用】F2キーで、Joy-Conの通信チェック画面(<see cref="JoyConCheckScreen"/>)を開閉する。開いている間は、どのボタンにも反応しない。
    /// </summary>
    public sealed class TitlePanel : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultTransitionDelaySeconds = 0.35f;
        private const float MaxReleaseWaitSeconds = 3f;

        [SerializeField] private LobbyFlowController _flowController;
        [SerializeField, Tooltip("ボタンが押された瞬間に決定演出(Submit)を再生するUI。未設定なら演出なしで遷移する。")]
        private UiFeedback _pressFeedback;
        [SerializeField, Tooltip("ボタンが押されてから人数選択画面へ遷移するまでの待ち時間(秒)。決定演出を見せる時間。")]
        private float _transitionDelaySeconds = DefaultTransitionDelaySeconds;
        [SerializeField, Tooltip("クレジットを開くボタンの領域。マウスでここをクリックするとクレジットが開く(押した位置がこの矩形の中かで判定する)。未設定ならクレジット機能はなし。")]
        private RectTransform _creditButton;
        [SerializeField, Tooltip("クレジットの表示。最初は非表示(非アクティブ)にしておく。開閉はこのパネルが行う。")]
        private CreditPanel _creditPanel;

        private DisposableBag _inputBag = new();
        private InputAction _creditOpenAction;
        private JoyConCheckScreen _joyConCheckScreen;
        private bool _isInputArmed;
        private bool _isTransitioning;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        private bool IsCreditAvailable => _creditButton != null && _creditPanel != null;

        private bool IsCreditOpen => _creditPanel != null && _creditPanel.IsOpen;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void OnEnable()
        {
            _isTransitioning = false;
            ArmAnyButtonInputAsync(destroyCancellationToken).Forget();
        }

        /// <summary>
        /// すべてのボタンが離されるのを待ってから、「どのボタンでも」の入力の待ち受けを始める。
        /// シーン遷移の幕の裏で有効になった場合は、先に幕が開き切るのを待つ(幕の裏で押したボタンで、見えないまま人数選択へ進まないように)。
        /// 押した同じフレームに有効になった場合、そのフレームの「押された」を拾ってしまうため、離れていても最低1フレームは待つ。
        /// 故障などで離されないボタンがあっても永久に待たないよう、待つのは最大 <see cref="MaxReleaseWaitSeconds"/> 秒まで。
        /// </summary>
        private async UniTaskVoid ArmAnyButtonInputAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);

            await SceneTransitionCurtain.WaitUntilOpenedAsync(linkedCts.Token);

            float waitedSeconds = 0f;
            do
            {
                await UniTask.Yield(PlayerLoopTiming.Update, linkedCts.Token);
                waitedSeconds += Time.unscaledDeltaTime;
            }
            while (InputSystemExtensions.IsAnyButtonHeld() && waitedSeconds < MaxReleaseWaitSeconds);

            // 待っている間に無効化された場合や、再有効化で別の待ち受けが先に始まっていた場合は、何もしない。
            if (!isActiveAndEnabled || _isInputArmed) return;

            _isInputArmed = true;

            // 上ボタンに割り当てられた実際のコントロール(各デバイスのボタン)を知るために、入力を有効にして持っておく。
            // 押された瞬間の処理は購読側で振り分けるので、このアクション自体のイベントは使わない。
            PartyGameActions actions = new();
            actions.Enable();
            _creditOpenAction = actions.Player.ButtonUp;
            actions.DisableAndDispose().AddTo(ref _inputBag);

            InputSystemExtensions.AnyButtonPressedAsObservable()
                .Subscribe(OnAnyButtonPressed)
                .AddTo(ref _inputBag);
        }

        private void OnDisable()
        {
            _inputBag.Dispose();
            _inputBag = new DisposableBag();
            _creditOpenAction = null;
            _isInputArmed = false;

            // 通信チェックはタイトルだけのもの。タイトルを離れたら残さない。
            CloseJoyConCheck();

            // パネルごと隠れるが、子のクレジットの表示は自分では消えないので、次に表示されたときに開いたままにならないよう閉じておく。
            if (_creditPanel != null)
            {
                _creditPanel.Close();
            }
        }

        /// <summary>
        /// ボタンが押されたときの振り分け。クレジットの表示中は閉じる、クレジットを開く操作なら開く、それ以外は人数選択画面へ遷移する。
        /// 遷移を始めたあとの押下は無視する(決定演出を見せている間に、二重に遷移しないため)。
        /// 運営用デバッグメニューの操作(<see cref="DebugMenuOverlay.IsMenuInput"/>)も無視する。
        /// F2キーは通信チェックの開閉にだけ使い、開いている間はほかのボタンをすべて無視する。
        /// </summary>
        private void OnAnyButtonPressed(InputControl control)
        {
            if (_isTransitioning || DebugMenuOverlay.IsMenuInput(control)) return;

            if (IsJoyConCheckKey(control))
            {
                ToggleJoyConCheck();
                return;
            }

            // 通信チェックでは、調べるためにJoy-Conのボタンを押すので、タイトルは反応しない。
            if (_joyConCheckScreen != null) return;

            if (IsCreditOpen)
            {
                // マウスでパネルの中を押したときは、スクロールバーのドラッグなどの操作なので閉じない(パネルの外を押したときは閉じる)。
                if (control.device is Mouse mouse && _creditPanel.ContainsScreenPoint(mouse.position.ReadValue())) return;

                _creditPanel.Close();
                return;
            }

            if (IsCreditOpenPress(control))
            {
                _creditPanel.Open();
                return;
            }

            _isTransitioning = true;
            TransitionAsync(destroyCancellationToken).Forget();
        }

        private static bool IsJoyConCheckKey(InputControl control)
        {
            return control.device is Keyboard keyboard && control == keyboard.f2Key;
        }

        private void ToggleJoyConCheck()
        {
            if (_joyConCheckScreen != null)
            {
                CloseJoyConCheck();
                return;
            }

            _joyConCheckScreen = JoyConCheckScreen.Create();
        }

        private void CloseJoyConCheck()
        {
            if (_joyConCheckScreen == null) return;

            Destroy(_joyConCheckScreen.gameObject);
            _joyConCheckScreen = null;
        }

        /// <summary>
        /// 押されたボタンが、クレジットを開く操作か。上ボタン(ButtonUp)の割り当てのボタン、または、
        /// クレジットボタンの上でのマウスのボタン(クリック)ならtrue。
        /// </summary>
        private bool IsCreditOpenPress(InputControl control)
        {
            if (!IsCreditAvailable) return false;

            if (control.device is Mouse mouse && _creditButton.ContainsScreenPoint(mouse.position.ReadValue())) return true;

            if (_creditOpenAction == null) return false;

            foreach (InputControl boundControl in _creditOpenAction.controls)
            {
                if (boundControl == control) return true;
            }

            return false;
        }

        private async UniTaskVoid TransitionAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);

            if (_pressFeedback != null)
            {
                _pressFeedback.Play(UiFeedbackTrigger.Submit);
            }

            await UniTask.Delay(TimeSpan.FromSeconds(_transitionDelaySeconds), cancellationToken: linkedCts.Token);
            _flowController.GoToPlayerCountSelect();
        }
    }
}
