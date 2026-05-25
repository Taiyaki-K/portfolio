using System.Collections.Generic;

using R3;

using RECO.Core;

namespace RECO.Menu
{
    public class MapMenuDataViewModel
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>
        /// ViewModel内で、特定の場所にいるキャラクターとその配置タイプを表す構造体。
        /// </summary>
        public readonly struct CharacterMapInfo
        {
            public readonly CharacterType Character;
            public readonly NPCPlacementType PlacementType;

            public CharacterMapInfo(CharacterType character, NPCPlacementType placementType)
            {
                Character = character;
                PlacementType = placementType;
            }
        }

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        // MenuUseCase（DataBinder）でこの中身が更新され、Menu（Panel等）がこれを購読する
        public ReactiveProperty<Dictionary<LocationType, List<CharacterMapInfo>>> LocationData { get; } = new();

    }
}
