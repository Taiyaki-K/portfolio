using System.Threading;

using UnityEngine;
using UnityEngine.InputSystem;

using Cysharp.Threading.Tasks;

namespace Party.AppCore
{
    /// <summary>
    /// Bootstrapシーン(DontDestroyOnLoad)に配置する、展示当日向けの緊急リセット用コンポーネント。
    /// どのシーンにいてもEscキー1つでタイトル(Lobby)へ強制的に戻れる。GameSessionの状態は
    /// 次の<see cref="GameSession.StartSessionAsync"/>で改めてリセットされるため、ここでは
    /// タイトルへの遷移だけを担当する。
    /// </summary>
    public sealed class EmergencyResetController : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private bool _isResetting;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            if (_isResetting) return;
            if (Keyboard.current == null) return;
            if (!Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (GameSession.Instance == null) return;

            _isResetting = true;
            ResetToTitleAsync(destroyCancellationToken).Forget();
        }

        private async UniTaskVoid ResetToTitleAsync(CancellationToken ct)
        {
            // タイトルへの遷移が失敗・中断しても、次のEscを受け付けられるようにフラグを必ず戻す。
            try
            {
                await GameSession.Instance.ReturnToTitleAsync(ct);
            }
            finally
            {
                _isResetting = false;
            }
        }
    }
}
