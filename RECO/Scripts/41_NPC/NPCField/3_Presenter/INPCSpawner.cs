using RECO.Core;
using UnityEngine;

namespace RECO.NPC
{
    public interface INPCSpawner
    {
        void Spawn(CharacterType type, LocationType location, string spotName);
        void Despawn(CharacterType type);
        void ClearAll();
    }
}
