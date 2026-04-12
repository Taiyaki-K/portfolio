using RECO.Character;
using Sirenix.OdinInspector;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace RECO.NPC
{
    public class NPCLifetimeScope : LifetimeScope
    {
        [Title("Views")]
        [SerializeField] private CharacterEntityInstaller _characterInstaller;
        [SerializeField] private NPCDialogueTrigger _dialogueTrigger;

        protected override void Configure(IContainerBuilder builder)
        {
            Install(builder, _characterInstaller);

            // CharacterTypeはInstaller内で登録されてるものを使用
            builder.RegisterComponent<NPCDialogueTrigger>(_dialogueTrigger);
        }

        /// <summary>
        /// 安全に IInstaller を実行するヘルパーメソッド
        /// </summary>
        private void Install(IContainerBuilder builder, IInstaller installer)
        {
            if (installer != null)
            {
                installer.Install(builder);
            }
            else
            {
                Debug.LogError($"[NPCLifetimeScope] Installerがアタッチされていません");
            }
        }
    }
}
