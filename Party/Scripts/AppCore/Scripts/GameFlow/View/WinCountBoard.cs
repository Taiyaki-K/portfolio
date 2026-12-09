using System.Collections.Generic;

using TMPro;
using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// プレイヤー別の累計勝利数と「準備OK」状態を表示する共有ボード。Overview / Result / FinalResult で使う。
    /// 参加人数分の行だけを表示し、<see cref="Refresh"/> で <see cref="GameSession"/> の現在値に更新する。
    /// </summary>
    public sealed class WinCountBoard : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        // 文字の後ろに濃紺の半透明の下地(TextBackdrop)を敷いているので、明るめの赤にする(真っ赤は暗い地の上で沈んで読みにくい)。
        private const string NotReadyText = "<color=#FF8A8A>確認中</color>";
        private const string ReadyText = "<color=green>OK!</color>";

        [SerializeField, Tooltip("各プレイヤー行の親オブジェクト。要素0〜3がPlayer1〜4に対応し、参加人数に応じてSetActiveする。")]
        private List<GameObject> _playerRoots;
        [SerializeField] private TextMeshProUGUI[] _playerLabels;
        [SerializeField] private TextMeshProUGUI[] _readyLabels;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void OnEnable()
        {
            Refresh();
        }

        /// <summary>
        /// 表示を <see cref="GameSession"/> の現在の勝利数で更新し、準備OK状態を未準備にリセットする。
        /// </summary>
        public void Refresh()
        {
            GameSession session = GameSession.Instance;
            if (session == null) return;

            for (int i = 0; i < _playerLabels.Length; i++)
            {
                bool isParticipating = i < session.PlayerCount;
                _playerRoots[i].SetActive(isParticipating);

                if (isParticipating)
                {
                    _playerLabels[i].text = $"{PlayerLabelHelper.For(i)}: {session.GetWinCount(i)}";
                    _readyLabels[i].text = NotReadyText;
                }
            }
        }

        /// <summary>指定したプレイヤーがボタンを押したことを「準備OK」表示に反映する。</summary>
        public void SetReady(int playerIndex)
        {
            if (playerIndex < 0 || playerIndex >= _readyLabels.Length) return;
            _readyLabels[playerIndex].text = ReadyText;
        }

        /// <summary>指定したプレイヤーが「準備OK」を取り消したことを表示に反映する。</summary>
        public void SetNotReady(int playerIndex)
        {
            if (playerIndex < 0 || playerIndex >= _readyLabels.Length) return;
            _readyLabels[playerIndex].text = NotReadyText;
        }
    }
}
