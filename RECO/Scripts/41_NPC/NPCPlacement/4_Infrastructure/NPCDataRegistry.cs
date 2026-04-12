using RECO.Core;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;

namespace RECO.NPC
{
    [CreateAssetMenu(fileName = "NPCDataRegistry", menuName = "RECO/System/NPC/NPCDataRegistry")]
    public class NPCDataRegistry : ScriptableObject
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [Title("Daily Schedules")]
        [ReadOnly]
        [SerializeField] private List<NPCScheduleData> _schedules = new();

        [Title("Event Scenarios")]
        [ReadOnly]
        [SerializeField] private List<NPCOverrideScenario> _events = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public IReadOnlyList<NPCScheduleData> Schedules => _schedules;
        public IReadOnlyList<NPCOverrideScenario> Events => _events;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
#if UNITY_EDITOR
        [Button("Collect All Assets", ButtonSizes.Large)]
        private void CollectAll()
        {
            UnityEditor.Undo.RecordObject(this, "Collect Schedules and Events");

            // scheduleの処理
            _schedules.Clear();
            var schedules = EditorAssetUtility.FindAndLoadAssets<NPCScheduleData>();
            _schedules.AddRange(schedules);

            // Scenerioの処理
            _events.Clear();
            var events = EditorAssetUtility.FindAndLoadAssets<NPCOverrideScenario>();
            _events.AddRange(events);

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
        }
#endif
    }
}
