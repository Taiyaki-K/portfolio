using UnityEngine.InputSystem;

using R3;

namespace RECO.Input
{
    public static class InputSystemExtensions
    {
        // 押した瞬間 (Performed)
        public static Observable<InputAction.CallbackContext> PerformedAsObservable(this InputAction action)
        {
            return Observable.FromEvent<InputAction.CallbackContext>(
                h => action.performed += h,
                h => action.performed -= h
            );
        }

        // 離した瞬間 (Canceled)
        public static Observable<InputAction.CallbackContext> CanceledAsObservable(this InputAction action)
        {
            return Observable.FromEvent<InputAction.CallbackContext>(
                h => action.canceled += h,
                h => action.canceled -= h
            );
        }

        // 押し始め (Started)
        public static Observable<InputAction.CallbackContext> StartedAsObservable(this InputAction action)
        {
            return Observable.FromEvent<InputAction.CallbackContext>(
                h => action.started += h,
                h => action.started -= h
            );
        }
    }
}