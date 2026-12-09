using TMPro;
using UnityEngine;
using UnityEngine.UI;

using R3;

namespace Party.AppCore
{
    /// <summary>
    /// コントローラー接続画面で1人分の接続状態を表示するカード。
    /// 接続済みなら<c>_colorGraphic</c>がそのプレイヤーのカラー(<see cref="PlayerColorPalette"/>)に染まり、未接続ならグレーになる。
    /// 未接続から接続済みに変わった瞬間には、<see cref="UiFeedback"/> の Submit 演出を再生する(ポンと跳ねる、SEを鳴らす、など)。
    /// 接続済みから未接続に変わった瞬間(上ボタンでの解除、コントローラーの切断・取り外し)には、外れた用の <see cref="UiFeedback"/> の Submit 演出を再生する。
    /// どちらも、カードが表示されていない間(接続画面以外・参加人数の外)は再生しない(<see cref="UiFeedback.Play"/> が無効なオブジェクトでは何もしないため)。
    /// カードの上に立つキャラクターは <see cref="PlayerAvatar"/> が担当する(このカードとは独立して、同じ接続状態を見ている)。
    /// <b><c>_colorGraphic</c>には、カード本体全体ではなく、名前タグの背景など小さなアクセント部分を指定すること。</b>
    /// カード全体を染めると、接続画面の背景(<see cref="PlayerJoinBackground"/>)も同じプレイヤーカラーに塗られるため、
    /// カード・背景・キャラクターの3つが同色になって、その前に立つキャラクターが見えにくくなる
    /// (この問題への対処は<c>Sprites/PlayerAvatar/AvatarBackdrop.png</c>も参照)。
    /// </summary>
    public sealed class PlayerSlot : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string DefaultConnectedText = "接続済み";
        private const string DefaultDisconnectedText = "ボタンを押して参加!";

        [SerializeField] private int _playerIndex;
        [SerializeField] private PlayerColorPalette _palette;
        [SerializeField, Tooltip("プレイヤーカラーで染めるカードの枠や背景。注意: 接続時の演出(UiFeedback)を付けるオブジェクトの色は、演出の初期状態に戻されるため、UiFeedbackはこのカードの親に付け、ここには子のImageを指定する。")]
        private Graphic _colorGraphic;
        [SerializeField, Tooltip("「P1」などの名前を表示するラベル。任意。")]
        private TextMeshProUGUI _nameLabel;
        [SerializeField] private TextMeshProUGUI _stateLabel;
        [SerializeField, Tooltip("接続された瞬間に Submit 演出を再生するUiFeedback。任意。")]
        private UiFeedback _connectFeedback;
        [SerializeField, Tooltip("接続が外れた瞬間(上ボタンでの解除、コントローラーの切断・取り外し)に Submit 演出を再生するUiFeedback。任意。接続の UiFeedback とは別に、もう1つ付けて指定する(同じオブジェクトでよい)。")]
        private UiFeedback _disconnectFeedback;
        [SerializeField] private Color _disconnectedColor = Color.gray;
        [SerializeField] private string _connectedText = DefaultConnectedText;
        [SerializeField] private string _disconnectedText = DefaultDisconnectedText;

        private bool _wasConnected;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Start()
        {
            if (_nameLabel != null)
            {
                _nameLabel.text = PlayerLabelHelper.For(_playerIndex);
            }

            PlayerAgentRepository.Instance.PlayerAgents[_playerIndex].ConnectionState
                .Subscribe(OnConnectionStateChanged)
                .AddTo(this);
        }

        private void OnConnectionStateChanged(PlayerConnectionState state)
        {
            bool isConnected = state == PlayerConnectionState.Connected;

            if (_stateLabel != null)
            {
                _stateLabel.text = isConnected ? _connectedText : _disconnectedText;
            }

            if (_colorGraphic != null && _palette != null)
            {
                _colorGraphic.color = isConnected ? _palette.GetColor(_playerIndex) : _disconnectedColor;
            }

            // 最初の通知では _wasConnected が false なので、未接続なら何も再生しない(接続済みなら、今までどおり接続の演出を再生する)。
            if (isConnected != _wasConnected)
            {
                UiFeedback feedback = isConnected ? _connectFeedback : _disconnectFeedback;
                if (feedback != null) feedback.Play(UiFeedbackTrigger.Submit);
            }

            _wasConnected = isConnected;
        }
    }
}
