using System;
using System.Collections.Generic;

using UnityEngine;

using R3;

namespace Party.AppCore
{
    /// <summary>
    /// 「参加プレイヤー全員がボタンを押したら次へ進む」という、共有画面(Overview/Result/FinalResult)で
    /// 繰り返し使う入力購読をまとめた拡張メソッド。
    /// </summary>
    public static class PlayerInputExtensions
    {
        /// <summary>
        /// 参加人数(<paramref name="playerCount"/>)分のプレイヤー全員が右ボタン(<see cref="PlayerAgent.ButtonRight"/>)を押したら
        /// <paramref name="onAllConfirmed"/> を呼ぶ購読を張る。各プレイヤーが押した瞬間には
        /// <paramref name="onPlayerConfirmed"/>(押したプレイヤーのIndex)が個別に呼ばれる(準備OK表示などに使う)。
        /// 確定済みのプレイヤーが下ボタン(<see cref="PlayerAgent.ButtonDown"/>)を押すと確定を取り消し、
        /// <paramref name="onPlayerCanceled"/>(取り消したプレイヤーのIndex)が呼ばれる。
        /// 購読時点で既に押されている状態は無視し、実際の押下エッジだけを拾う。
        /// 購読は <paramref name="owner"/> の破棄に連動して解除される。
        /// </summary>
        public static void SubscribeAllPlayersConfirm(
            this PlayerAgentRepository repository,
            int playerCount,
            Action<int> onPlayerConfirmed,
            Action<int> onPlayerCanceled,
            Action onAllConfirmed,
            Component owner)
        {
            if (repository == null) throw new ArgumentNullException(nameof(repository));
            if (onPlayerConfirmed == null) throw new ArgumentNullException(nameof(onPlayerConfirmed));
            if (onPlayerCanceled == null) throw new ArgumentNullException(nameof(onPlayerCanceled));
            if (onAllConfirmed == null) throw new ArgumentNullException(nameof(onAllConfirmed));
            if (owner == null) throw new ArgumentNullException(nameof(owner));

            IReadOnlyList<PlayerAgent> agents = repository.PlayerAgents;
            bool[] confirmedFlags = new bool[playerCount];
            int remainingCount = playerCount;

            for (int i = 0; i < playerCount; i++)
            {
                int playerIndex = i;
                agents[playerIndex].ButtonRight
                    .Skip(1)
                    .Where(isPressed => isPressed)
                    .Subscribe(_ =>
                    {
                        if (confirmedFlags[playerIndex]) return;

                        confirmedFlags[playerIndex] = true;
                        remainingCount--;
                        onPlayerConfirmed(playerIndex);

                        if (remainingCount == 0) onAllConfirmed();
                    })
                    .AddTo(owner);

                agents[playerIndex].ButtonDown
                    .Skip(1)
                    .Where(isPressed => isPressed)
                    .Subscribe(_ =>
                    {
                        if (!confirmedFlags[playerIndex]) return;

                        confirmedFlags[playerIndex] = false;
                        remainingCount++;
                        onPlayerCanceled(playerIndex);
                    })
                    .AddTo(owner);
            }
        }
    }
}
