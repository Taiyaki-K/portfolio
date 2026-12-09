using System.Collections.Generic;

namespace Party.AppCore
{
    /// <summary>
    /// 次にプレイするミニゲームを決める抽選ロジック。
    /// <see cref="GameSession"/> が Serializable Interface 経由で保持し、Inspectorで実装を差し替えられる。
    /// 「毎回ランダム」「全ミニゲームを一巡させる」など仕様が変わったら別実装を追加して差し替える。
    /// </summary>
    public interface IMiniGameSelector
    {
        /// <summary>
        /// 次にプレイするミニゲームを1つ選んで返す。
        /// </summary>
        /// <param name="candidates">現在の参加人数でプレイ可能なミニゲーム一覧(呼び出し側で絞り込み済み・1つ以上)。</param>
        /// <param name="history">これまでに出題したミニゲーム(古い順)。</param>
        MiniGameDefinition SelectNext(
            IReadOnlyList<MiniGameDefinition> candidates,
            IReadOnlyList<MiniGameDefinition> history);
    }
}
