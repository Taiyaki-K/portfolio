using System;
using System.Collections.Generic;
using System.Threading;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Cysharp.Threading.Tasks;
using KanKikuchi.AudioManager;

namespace Party.AppCore
{
    /// <summary>
    /// ミニゲーム開始前の概要画面。次にプレイするミニゲームの説明・操作説明と現在の勝利数を表示し、
    /// 参加プレイヤー全員がボタンを押したら本編シーンへ進む。
    /// 操作説明は <see cref="MiniGameDefinition.ControlGuide"/> を <see cref="ControllerGuide"/> に渡して表示する(未入力なら非表示)。
    /// 「準備OK」の受付は、シーン遷移の幕(<see cref="SceneTransitionCurtain"/>)が開き切ってから始める
    /// (前の画面で連打したボタンが、幕の裏で「準備OK」として数えられて、説明を読む前に本編へ進んでしまわないように)。
    /// 全員がそろったら、全員の「OK!」を <c>_advanceDelaySeconds</c> 秒見せてから本編へ進む。この間の取り消しは受け付けない。
    /// 効果音は、準備OK・取り消し・全員そろった、の3つ(空なら鳴らさない)。最後の1人が押した瞬間は、準備OKの音の代わりに
    /// 全員そろった音だけを鳴らす(2つが同時に重ならないように)。
    /// </summary>
    public sealed class OverviewPanel : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultAdvanceDelaySeconds = 1f;

        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _descriptionLabel;
        [SerializeField] private Image _illustration;
        [SerializeField] private ControllerGuide _controllerGuide;
        [SerializeField] private WinCountBoard _winCountBoard;
        [SerializeField, Min(0f), Tooltip("全員が準備OKになってから、本編へ進むまでの待ち時間(秒)。全員そろった状態を見せる時間。この間の取り消しは受け付けない。")]
        private float _advanceDelaySeconds = DefaultAdvanceDelaySeconds;

        [Header("効果音(空なら鳴らさない)")]
        [SerializeField, Tooltip("1人が「準備OK」になった瞬間(表示が「OK!」に変わるのと同時)に鳴らす音。最後の1人のときは、全員そろった音が入っていれば、そちらだけを鳴らす。")]
        private AudioClip _readySe;
        [SerializeField, Tooltip("「準備OK」を取り消した瞬間(表示が「確認中」に戻るのと同時)に鳴らす音。")]
        private AudioClip _cancelSe;
        [SerializeField, Tooltip("全員が「準備OK」になった瞬間(最後の1人が押した瞬間)に鳴らす音。このときは準備OKの音を鳴らさない。空なら、最後の1人にも準備OKの音を鳴らす。")]
        private AudioClip _allReadySe;

        private int _playerCount;
        private int _readyCount;
        private bool _isAdvancing;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Start()
        {
            GameSession session = GameSession.Instance;
            if (session == null || session.CurrentMiniGame == null || PlayerAgentRepository.Instance == null)
            {
                Debug.LogError("[OverviewPanel] GameSession/CurrentMiniGame/PlayerAgentRepository が未初期化です。Lobbyから開始してください。");
                return;
            }

            MiniGameDefinition definition = session.CurrentMiniGame;
            _titleLabel.text = definition.GameName;
            _descriptionLabel.text = definition.OverviewText;
            ApplyIllustration(definition.OverviewSprite);
            _winCountBoard.Refresh();

            _playerCount = session.PlayerCount;
            AcceptConfirmAfterCurtainOpenedAsync(_playerCount).Forget();

            // 先に進む受付(の開始)より後に置く: 操作説明の配線ミスで、Overviewから先へ進めなくなるのを避けるため。
            ApplyControlGuide(definition.ControlGuide);
        }

        /// <summary>
        /// シーン遷移の幕が開き切ってから、全員確認の受付を始める。幕の裏で押されたボタンを「準備OK」として数えないため。
        /// 受付を始めた時点で押しっぱなしのボタンも数えない(押し直すと数える。<see cref="PlayerInputExtensions.SubscribeAllPlayersConfirm"/> の仕様)。
        /// 遷移中でなければ(このメソッドを呼んだ時点で)すぐに受付を始める。
        /// </summary>
        private async UniTaskVoid AcceptConfirmAfterCurtainOpenedAsync(int playerCount, CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            await SceneTransitionCurtain.WaitUntilOpenedAsync(linkedCts.Token);

            PlayerAgentRepository.Instance.SubscribeAllPlayersConfirm(
                playerCount, OnPlayerConfirmed, OnPlayerCanceled, OnAllConfirmed, this);

            PlayControlGuideAttention();
        }

        /// <summary>
        /// 幕が開き切ったところで、操作の図を一度弾ませて目を向けさせる(図の <see cref="UiFeedback"/> の Submit)。
        /// 図に演出が付いていなければ(または操作説明が無く、図が非表示なら)何も起きない。
        /// </summary>
        private void PlayControlGuideAttention()
        {
            if (_controllerGuide == null || !_controllerGuide.TryGetComponent(out UiFeedback feedback)) return;

            feedback.Play(UiFeedbackTrigger.Submit);
        }

        private void ApplyControlGuide(IReadOnlyList<ControllerGuideEntry> entries)
        {
            if (_controllerGuide == null)
            {
                Debug.LogError("[OverviewPanel] _controllerGuide が未割り当てです。Overviewシーンの OverviewPanel に ControllerGuide を割り当ててください。");
                return;
            }

            bool hasEntries = entries.Count > 0;
            _controllerGuide.gameObject.SetActive(hasEntries);

            if (hasEntries)
            {
                _controllerGuide.Show(entries);
            }
        }

        private void ApplyIllustration(Sprite sprite)
        {
            bool hasSprite = sprite != null;
            _illustration.gameObject.SetActive(hasSprite);

            if (hasSprite)
            {
                _illustration.sprite = sprite;
            }
        }

        /// <summary>
        /// 1人が「準備OK」になったときの表示と音。この1人で全員がそろう場合は、すぐあと(同じフレーム)に
        /// <see cref="OnAllConfirmed"/> が全員そろった音を鳴らすので、準備OKの音は鳴らさない(全員そろった音が空なら鳴らす)。
        /// </summary>
        private void OnPlayerConfirmed(int playerIndex)
        {
            // 全員そろって進むのを待っている間は、取り消しを無視しているので、押し直しも無視する(表示は「OK!」のまま)。
            if (_isAdvancing) return;

            _winCountBoard.SetReady(playerIndex);
            _readyCount++;

            bool completesAll = _readyCount >= _playerCount;
            if (completesAll && _allReadySe != null) return;

            PlaySe(_readySe);
        }

        private void OnPlayerCanceled(int playerIndex)
        {
            // 全員そろって進むのを待っている間は、取り消しを受け付けない(表示も「OK!」のまま残す)。
            if (_isAdvancing) return;

            _winCountBoard.SetNotReady(playerIndex);
            _readyCount--;
            PlaySe(_cancelSe);
        }

        private void OnAllConfirmed()
        {
            if (_isAdvancing) return;

            _isAdvancing = true;
            PlaySe(_allReadySe);
            AdvanceAfterDelayAsync().Forget();
        }

        private static void PlaySe(AudioClip clip)
        {
            if (clip == null) return;

            SEManager.Instance.Play(clip);
        }

        /// <summary>
        /// 全員の「OK!」がそろった状態を <c>_advanceDelaySeconds</c> 秒見せてから、本編へ進む。
        /// 待ち時間は <c>Time.timeScale</c> に従う(コントローラーの切断で一時停止している間は進まない)。
        /// </summary>
        private async UniTaskVoid AdvanceAfterDelayAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            await UniTask.Delay(TimeSpan.FromSeconds(_advanceDelaySeconds), cancellationToken: linkedCts.Token);

            // 遷移には、このオブジェクトの寿命トークンを渡さない。本編の読み込みでこのオブジェクトが破棄された瞬間に、
            // 遷移の残り(本編の購読・幕を開く)がキャンセルされてしまうため。遷移は常駐する GameSession の寿命に任せる。
            GameSession.Instance.AdvanceToMiniGameAsync().Forget();
        }
    }
}
