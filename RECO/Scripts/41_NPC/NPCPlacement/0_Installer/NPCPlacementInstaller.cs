using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using Sirenix.OdinInspector;
using VContainer;
using VContainer.Unity;

using RECO.Core;

namespace RECO.NPC
{
    public class NPCPlacementInstaller : SerializedMonoBehaviour, IInstaller
    {
        [Header("Scriptable Objects")]
        [SerializeField] private NPCDataRegistry _dataRegistry;

        void IInstaller.Install(IContainerBuilder builder)
        {
            // Infra
            builder.RegisterInstance(_dataRegistry);

            // Domain
            // NPCPlacementModel は IEnumerable<CharacterType> を要求するので、Enumの全値を渡す
            IEnumerable<CharacterType> allCharacters = Enum.GetValues(typeof(CharacterType)).Cast<CharacterType>();
            builder.Register<NPCPlacementModel>(Lifetime.Singleton)
                .WithParameter(allCharacters);
            builder.RegisterEntryPoint<NPCPlacementCalculator>(Lifetime.Singleton);
        }
    }
}