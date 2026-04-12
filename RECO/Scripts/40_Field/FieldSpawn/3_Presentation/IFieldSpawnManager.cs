using RECO.Core;
using System;

namespace RECO.Field
{
    public interface IFieldSpawnManager
    {
        /// <summary>
        /// 現在のロケーションを渡し、各オブジェクトの表示/非表示を更新する
        /// </summary>
        /// <param name="currentLocation">現在のロケーション</param>
        /// <param name="evaluateFunc">条件が満たされているか判定する関数</param>
        void RefreshAll(LocationType currentLocation, Func<FieldObjectCondition, bool> evaluateFunc);
    }
}
