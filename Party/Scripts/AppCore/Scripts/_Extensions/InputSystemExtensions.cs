using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

using R3;

namespace Party.AppCore
{
    /// <summary>
    /// InputActionの各種イベントをR3のObservableに変換する拡張メソッド。
    /// </summary>
    public static class InputSystemExtensions
    {
        /// <summary>
        /// どのデバイスの、どのボタン(キーボードのキー、マウスのボタン、ゲームパッドのボタン、Joy-Conのボタン)でも、押された瞬間をObservable化する。
        /// 「PRESS ANY BUTTON」画面向け。スティックの傾きやマウスの移動は含まない。
        /// 購読を解除するまで、押されるたびに流れる(1回だけ欲しいときは <c>Take(1)</c> を付ける)。
        /// なお <c>InputSystem.onAnyButtonPress</c> は使わない。Joy-Conのように独自のHIDレポートを受け取って内部で状態へ変換するデバイスでは、
        /// 変換前の生イベントを解釈しようとして例外を出し続けるため、毎フレーム各デバイスの状態を読む方式にしている。
        /// 1フレームに複数のボタンが同時に押された場合は、最初に見つかった1つだけが流れる。
        /// </summary>
        public static Observable<InputControl> AnyButtonPressedAsObservable()
        {
            return Observable.EveryUpdate()
                .Select(_ => FindButtonPressedThisFrame())
                .Where(control => control != null);
        }

        /// <summary>
        /// いずれかのデバイスで、いずれかのボタン(キーボードのキー、マウスのボタン、ゲームパッドのボタン)が今押されているかを返す。
        /// <see cref="AnyButtonPressedAsObservable"/> は、購読を始めたのと同じフレームに押された分も拾ってしまうため、
        /// 「戻る」などで押した(または押しっぱなしの)まま画面が切り替わった直後に、その押下を新しい画面の入力として拾わないよう、
        /// 画面が有効になった直後に「全ボタンが離されるまで待つ」判定に使う。
        /// スティックの倒れを表す合成のボタンや、ノイズの多いコントロールは無視する(スティックのドリフトで、いつまでも「押されている」扱いにならないため)。
        /// </summary>
        public static bool IsAnyButtonHeld()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                foreach (InputControl control in device.allControls)
                {
                    if (control is ButtonControl button && !button.synthetic && !button.noisy && button.isPressed)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>このフレームに押された(押されていない状態から押された状態になった)ボタンを1つ返す。なければnull。</summary>
        private static InputControl FindButtonPressedThisFrame()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (!device.wasUpdatedThisFrame) continue;

                foreach (InputControl control in device.allControls)
                {
                    // スティックの上下左右やキーボードのanyKeyなどの合成ボタン(synthetic)は、元の操作と二重に数えないよう除外する。
                    if (control is ButtonControl button && !button.synthetic && button.wasPressedThisFrame)
                    {
                        return button;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// 押した瞬間(Started)をObservable化する。
        /// </summary>
        public static Observable<InputAction.CallbackContext> StartedAsObservable(this InputAction action)
        {
            return Observable.FromEvent<InputAction.CallbackContext>(
                h => action.started += h,
                h => action.started -= h);
        }

        /// <summary>
        /// 値が確定した瞬間(Performed)をObservable化する。
        /// </summary>
        public static Observable<InputAction.CallbackContext> PerformedAsObservable(this InputAction action)
        {
            return Observable.FromEvent<InputAction.CallbackContext>(
                h => action.performed += h,
                h => action.performed -= h);
        }

        /// <summary>
        /// 離した瞬間(Canceled)をObservable化する。
        /// </summary>
        public static Observable<InputAction.CallbackContext> CanceledAsObservable(this InputAction action)
        {
            return Observable.FromEvent<InputAction.CallbackContext>(
                h => action.canceled += h,
                h => action.canceled -= h);
        }
    }
}
