using RECO.Core;
using RECO.Condition;
using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace RECO.NPC
{
    [Serializable]
    public class NPCScheduleEntry
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        // --- 開発用メモ ---
        [VerticalGroup("Memo")]
        [HideLabel] // ラベルを消してスッキリさせる
        [TextArea(5,5)] // 複数行入力できるようにする（「表示が」5行、入力は無限に可能）
        [SerializeField] private string _description;

        // --- Settings ---
        [VerticalGroup("Settings")]
        [SerializeField] private NPCPlacementInfo _placementInfo;

        // --- Condition (Phase) ---
        [VerticalGroup("Condition")]
        [SerializeField] private ConditionReference _condition;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public NPCPlacementInfo PlacementInfo
        {
            get
            {
                var info = _placementInfo;
                info.PlacementType = NPCPlacementType.ScheduleEvent; // 絶対にScheduleEventにする
                return info;
            }
        }

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public bool Evaluate(ConditionContext context) => _condition.Evaluate(context);
    }
}
