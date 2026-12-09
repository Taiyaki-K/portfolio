using System.Threading;

using UnityEngine;

using Cysharp.Threading.Tasks;
using DG.Tweening;
using KanKikuchi.AudioManager;
using R3;

namespace Party.AppCore
{
    /// <summary>
    /// ミニゲーム本編開始前のカウントダウン(3→2→1→START)を表示する共有UI。
    /// <see cref="MiniGameBase.CountdownRemaining"/> を購読し、実際の演出は Inspector で選んだ
    /// <see cref="IStartCountdownEffect"/> に任せる(ミニゲームごとに演出を変えられる)。
    /// 効果音は演出の種類に関係なく、数字が変わる瞬間(3・2・1 と START)に鳴らす。
    /// 購読は、シーン遷移の幕(<see cref="SceneTransitionCurtain"/>)が開き切ってから始める(最初の「3」を幕の裏で出さないため)。
    /// このスクリプトは常に有効なオブジェクトに付け、見た目は <c>_visualRoot</c> 配下に置く
    /// (表示中だけスクリプトが有効化し、演出が終わると無効化する)。
    /// </summary>
    public sealed class StartCountdownPanel : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField, Tooltip("見た目一式の親。エディタ上ではInactiveにしておいてよい。カウントダウン開始時にスクリプトが有効化する。各演出のViewはこの配下から自動で探される。")]
        private GameObject _visualRoot;

        [SerializeReference, Tooltip("カウントダウンの演出。ドロップダウンで選ぶ。")]
        private IStartCountdownEffect _effect = new PopCountdownEffect();

        [Header("効果音(空なら鳴らさない)")]
        [SerializeField, Tooltip("3・2・1 の数字が出るたびに鳴らす音。")]
        private AudioClip _countSe;
        [SerializeField, Tooltip("START が出るときに鳴らす音。")]
        private AudioClip _startSe;

        private Sequence _currentSequence;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Start()
        {
            MiniGameBase miniGame = FindAnyObjectByType<MiniGameBase>();
            if (miniGame == null)
            {
                Debug.LogError("[StartCountdownPanel] シーン内にMiniGameBaseが見つかりません。");
                return;
            }

            if (_effect == null)
            {
                Debug.LogError("[StartCountdownPanel] Effect が未設定です。Inspectorで演出を選んでください。");
                return;
            }

            _effect.Bind(_visualRoot != null ? _visualRoot : gameObject);
            SetVisualActive(true);

            SubscribeAfterCurtainOpenedAsync(miniGame).Forget();
        }

        /// <summary>
        /// シーン遷移の幕が開き切ってから、カウントダウンを購読する。購読した瞬間に今の数字(最初の「3」)が出るため、
        /// 先に購読すると、幕の裏で「3」の演出と効果音が始まってしまう。<see cref="MiniGameBase"/> も、幕が開き切ってからカウントダウンを始める。
        /// 遷移中でなければ(シーンを単体で開いた場合も)、すぐに購読する。
        /// </summary>
        private async UniTaskVoid SubscribeAfterCurtainOpenedAsync(MiniGameBase miniGame, CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            await SceneTransitionCurtain.WaitUntilOpenedAsync(linkedCts.Token);

            miniGame.CountdownRemaining
                .Subscribe(PlayCount)
                .AddTo(this);
        }

        private void SetVisualActive(bool isActive)
        {
            if (_visualRoot != null) _visualRoot.SetActive(isActive);
        }

        private void PlayCount(int remaining)
        {
            AudioClip se = remaining > 0 ? _countSe : _startSe;
            if (se != null) SEManager.Instance.Play(se);

            _currentSequence?.Kill();
            _currentSequence = _effect.Play(remaining).SetLink(gameObject);

            if (remaining <= 0)
            {
                _currentSequence.OnComplete(() => SetVisualActive(false));
            }
        }
    }
}
