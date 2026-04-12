using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using VContainer;
using VContainer.Unity;
using Yarn.Unity;

using RECO.Core;
using RECO.Dialogue;
using RECO.Field;
using RECO.GameState;
using RECO.Location;
using RECO.Menu;
using RECO.NPC;
using RECO.Player;
using RECO.Services;
using RECO.Story;
using RECO.Character;
using RECO.Condition;
using RECO.MenuUseCase;

namespace RECO.MainGameApp
{
    public class MainGameSceneScope : LifetimeScope
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [Header("外部アセット")]
        [SerializeField] private DialogueRunner _dialogueRunner;

        [Header("MainGameApp")]
        [SerializeField] private MainGameAppInstaller _mainGameAppInstaller;

        [Header("Installers")]
        [SerializeField] private ServicesInstaller _servicesInstaller;

        [SerializeField] private CharacterGlobalInstaller _characterGlobalInstaller;
        [SerializeField] private CharacterEntityInstaller _characterEntityInstaller; // PlayerのEntity

        [SerializeField] private PlayerMovementInstaller _playerMovementInstaller;
        [SerializeField] private PlayerInteractionInstaller _playerInteractionInstaller;

        [SerializeField] private DialogueInstaller _dialogueInstaller;

        [SerializeField] private LocationInstaller _locationInstaller;

        [SerializeField] private StoryInstaller _storyInstaller;

        [SerializeField] private MenuInstaller _menuInstaller;

        [SerializeField] private ConditionInstaller _conditionInstaller;

        [SerializeField] private NPCFieldInstaller _npcFieldInstaller;
        [SerializeField] private NPCPlacementInstaller _npcPlacementInstaller;

        [SerializeField] private FieldRootInstaller _fieldRootInstaller;
        [SerializeField] private FieldSpawnInstaller _fieldSpawnInstaller;

        [SerializeField] private MenuUseCaseInstaller _menuUseCaseInstaller;

        [SerializeField] private GameStateInstaller _gameStateInstaller;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override void Configure(IContainerBuilder builder)
        {
            // ==========================================
            // 外部アセット
            // ==========================================
            builder.RegisterComponent(_dialogueRunner);

            // ==========================================
            // その他
            // ==========================================
            IEnumerable<CharacterType> allCharacters = Enum.GetValues(typeof(CharacterType)).Cast<CharacterType>();
            builder.RegisterInstance(allCharacters);

            // ==========================================
            // MainGame
            // ==========================================
            Install(builder, _mainGameAppInstaller);
            builder.InstallMainGameInput();

            // ==========================================
            // Installers
            // ==========================================
            Install(builder, _servicesInstaller);

            Install(builder, _characterGlobalInstaller);
            Install(builder, _characterEntityInstaller);

            Install(builder, _playerMovementInstaller);
            Install(builder, _playerInteractionInstaller);

            Install(builder, _dialogueInstaller);

            Install(builder, _locationInstaller);

            Install(builder, _storyInstaller);

            Install(builder, _menuInstaller);

            Install(builder, _conditionInstaller);

            Install(builder, _npcFieldInstaller);
            Install(builder, _npcPlacementInstaller);

            Install(builder, _fieldRootInstaller);
            Install(builder, _fieldSpawnInstaller);

            Install(builder, _menuUseCaseInstaller);

            Install(builder, _gameStateInstaller);
        }

        /// <summary>
        /// 安全に IInstaller を実行するヘルパーメソッド
        /// nullチェックとキャストをここで行います
        /// </summary>
        private void Install(IContainerBuilder builder, IInstaller installer)
        {
            // Inspectorでのアタッチ忘れ(null)もここで安全に弾ける
            if (installer != null)
            {
                installer.Install(builder);
            }
            else
            {
                // 必要ならWarningを出す（あるいは無視する設計ならログなしでOK）
                Debug.LogError($"[MainGameSceneScope] IInstallerを実装していないか、アタッチを忘れているInstallerがあります");
            }
        }
    }
}
