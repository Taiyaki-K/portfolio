using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;
using R3;

namespace Party.AppCore
{
    /// <summary>
    /// コントローラー接続画面の背景。画面を参加人数分の縦帯に均等分割する。スロットは常に4枠(<see cref="PlayerCountRule.Max"/>)
    /// 用意しておき、必要人数分だけを<see cref="HorizontalLayoutGroup"/>で有効化して均等割りする(スロットiは常にプレイヤーi)。
    /// 各帯は「灰色ベース」の上に、そのプレイヤーが接続すると「プレイヤーカラーの塗り」が下から上へせり上がって重なり、
    /// 切断すると引く。色とストライプ柄はメニュー(<see cref="PlayerJoinBackgroundMenu"/>)が作成時に焼き込むため、
    /// このコンポーネント自体はプレイヤーカラーを扱わない(見た目の切り替えは「塗りの高さ」だけを制御する)。
    /// 参加に必要な人数(<see cref="LobbyFlowController.RequiredPlayerCount"/>)ぶん全員がそろうと、中央に横線がスライドして出て、
    /// 「GAME START!」の案内(<see cref="_gameStartLabel"/>、<see cref="UiFeedback"/> のAppearで登場させる)を表示する。
    /// この案内は見た目だけで、実際の開始操作・判定は <see cref="ControllerConnectPanel"/> が引き続き担う。
    /// </summary>
    public sealed class PlayerJoinBackground : MonoBehaviour
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>プレイヤー1人分の帯。塗りの高さ(<see cref="RectTransform.anchorMax"/>のY)で、灰色⇔プレイヤーカラーを切り替える。</summary>
        [Serializable]
        private sealed class Slot
        {
            [SerializeField] private GameObject _root;
            [SerializeField] private RectTransform _fillRect;
            [SerializeField] private GameObject _divider;

            /// <summary>この帯を使う(必要人数に含まれる)かどうかと、左端の境界線を表示するかどうかを設定する。</summary>
            public void SetUsed(bool isUsed, bool showDivider)
            {
                _root.SetActive(isUsed);
                if (_divider != null) _divider.SetActive(showDivider);
            }

            /// <summary>演出なしで、即座に塗り済み/未塗りの状態にする(初期状態の反映用)。</summary>
            public void SetFillImmediate(bool isFilled)
            {
                Vector2 anchorMax = _fillRect.anchorMax;
                anchorMax.y = isFilled ? 1f : 0f;
                _fillRect.anchorMax = anchorMax;
            }

            /// <summary>塗りの高さを、下から上へ(または上から下へ)アニメーションさせる。</summary>
            public Tween AnimateFill(bool isFilled, float duration, Ease ease)
            {
                return DOTween.To(
                        () => _fillRect.anchorMax.y,
                        y =>
                        {
                            Vector2 anchorMax = _fillRect.anchorMax;
                            anchorMax.y = y;
                            _fillRect.anchorMax = anchorMax;
                        },
                        isFilled ? 1f : 0f,
                        duration)
                    .SetEase(ease);
            }
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultFillInDuration = 0.5f;
        private const float DefaultFillOutDuration = 0.3f;
        private const float DefaultCenterLineDuration = 0.35f;
        private const int SlotCount = 4;

        [SerializeField] private LobbyFlowController _flowController;
        [SerializeField, Tooltip("スロットを並べているHorizontalLayoutGroupの付いた親。人数変更時にレイアウトを再計算させるために使う。")]
        private RectTransform _bandsContainer;
        [SerializeField, Tooltip("要素数4固定。スロットiは常にプレイヤーiに対応する。")]
        private Slot[] _slots;
        [SerializeField] private float _fillInDuration = DefaultFillInDuration;
        [SerializeField] private float _fillOutDuration = DefaultFillOutDuration;
        [SerializeField] private Ease _fillInEase = Ease.OutCubic;
        [SerializeField] private Ease _fillOutEase = Ease.InCubic;
        [SerializeField, Tooltip("全員そろったときに左右からスライドして出す中央の横線。localScale.xを0→1にする。任意。")]
        private RectTransform _centerLine;
        [SerializeField] private float _centerLineDuration = DefaultCenterLineDuration;
        [SerializeField, Tooltip("全員そろったときに表示する「GAME START!」の案内。有効化された瞬間にUiFeedbackのAppearが自動で再生される。任意。")]
        private GameObject _gameStartLabel;

        private readonly bool[] _isSlotConnected = new bool[SlotCount];
        private readonly bool[] _hasReceivedInitialState = new bool[SlotCount];
        private readonly Tween[] _fillTweens = new Tween[SlotCount];
        private int _requiredPlayerCount;
        private bool _isAllConnected;
        private Tween _centerLineTween;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            if (_centerLine != null)
            {
                Vector3 scale = _centerLine.localScale;
                scale.x = 0f;
                _centerLine.localScale = scale;
            }

            if (_gameStartLabel != null) _gameStartLabel.SetActive(false);
        }

        private void Start()
        {
            if (_slots == null || _slots.Length < SlotCount)
            {
                Debug.LogError($"[PlayerJoinBackground] '{name}': _slots が未設定です(要素数{SlotCount}が必要)。" +
                               "メニュー「GameObject > UI > Party > Player Join Background」で作成し直してください。", this);
                return;
            }

            _flowController.RequiredPlayerCount
                .Subscribe(OnRequiredPlayerCountChanged)
                .AddTo(this);

            IReadOnlyList<PlayerAgent> playerAgents = PlayerAgentRepository.Instance.PlayerAgents;
            for (int i = 0; i < SlotCount && i < playerAgents.Count; i++)
            {
                int slotIndex = i;
                playerAgents[i].ConnectionState
                    .Subscribe(state => OnConnectionStateChanged(slotIndex, state))
                    .AddTo(this);
            }
        }

        private void OnRequiredPlayerCountChanged(int requiredPlayerCount)
        {
            _requiredPlayerCount = requiredPlayerCount;

            for (int i = 0; i < _slots.Length; i++)
            {
                bool isUsed = i < requiredPlayerCount;
                // 左端(0番目)は境界線を表示しない。使うスロットのうち先頭は常に0番目なので、この判定だけでよい。
                _slots[i].SetUsed(isUsed, isUsed && i > 0);
            }

            // HorizontalLayoutGroupは、SetActiveの直後だと古い幅のままになることがあるため、明示的に再計算させる。
            if (_bandsContainer != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_bandsContainer);
            }

            RefreshAllConnected();
        }

        private void OnConnectionStateChanged(int slotIndex, PlayerConnectionState state)
        {
            bool isConnected = state == PlayerConnectionState.Connected;
            bool isFirstValue = !_hasReceivedInitialState[slotIndex];
            _hasReceivedInitialState[slotIndex] = true;
            _isSlotConnected[slotIndex] = isConnected;

            _fillTweens[slotIndex]?.Kill();
            if (isFirstValue)
            {
                // シーン開始直後、前のセッションからの接続が残っている場合などに、いきなりせり上がって見えないようにする。
                _slots[slotIndex].SetFillImmediate(isConnected);
            }
            else
            {
                float duration = isConnected ? _fillInDuration : _fillOutDuration;
                Ease ease = isConnected ? _fillInEase : _fillOutEase;
                _fillTweens[slotIndex] = _slots[slotIndex].AnimateFill(isConnected, duration, ease).SetLink(gameObject);
            }

            RefreshAllConnected();
        }

        /// <summary>必要人数ぶん全員がそろっているかを確認し、変化していれば中央線と「GAME START!」を切り替える。</summary>
        private void RefreshAllConnected()
        {
            bool isAllConnected = _requiredPlayerCount > 0;
            for (int i = 0; i < _requiredPlayerCount && isAllConnected; i++)
            {
                if (!_isSlotConnected[i]) isAllConnected = false;
            }

            if (isAllConnected == _isAllConnected) return;
            _isAllConnected = isAllConnected;

            if (_gameStartLabel != null) _gameStartLabel.SetActive(isAllConnected);
            AnimateCenterLine(isAllConnected);
        }

        private void AnimateCenterLine(bool isVisible)
        {
            if (_centerLine == null) return;

            _centerLineTween?.Kill();
            _centerLineTween = _centerLine
                .DOScaleX(isVisible ? 1f : 0f, _centerLineDuration)
                .SetEase(isVisible ? Ease.OutBack : Ease.InBack)
                .SetLink(gameObject);
        }
    }
}
