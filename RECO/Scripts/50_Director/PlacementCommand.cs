using System;

using UnityEngine;

using Yarn.Unity;
using VContainer;

using RECO.Core;
using RECO.NPC;

namespace RECO.Director
{
    public class PlacementCommand : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private static PlacementCommand _instance;
        private NPCPlacementModel _placementModel;
        private DialogueRunner _dialogueRunner;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [Inject]
        public void Construct(NPCPlacementModel placementModel, DialogueRunner dialogueRunner)
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _dialogueRunner = dialogueRunner;
            _placementModel = placementModel;
        }

        /// <summary>
        /// ヘルパー関数
        /// Nodeのstringが有効か確認する
        /// </summary>
        private static bool IsValidNode(string nodeName)
        {
            if (string.IsNullOrEmpty(nodeName)) return false;
            return _instance._dialogueRunner.Dialogue.NodeExists(nodeName);
        }

        // ==========================================
        // Yarn Commands
        // ==========================================
        /// <summary>
        /// NPCの配置を一時的に上書きする
        /// 呼び出し例: <<npc_override_placement NPC_A Station Bench_Spot Node_Event_A>>
        /// </summary>
        [YarnCommand("npc_override_placement")]
        public static void OverridePlacement(string targetStr, string locationStr, string spotName, string yarnNode)
        {
            if (_instance == null || _instance._placementModel == null) return;

            // CharacterTypeのパース
            if (!Enum.TryParse<CharacterType>(targetStr, out var target))
            {
                Debug.LogWarning($"[PlacementCommand] CharacterType '{targetStr}' は存在しません。");
                return;
            }

            // LocationTypeのパース
            if (!Enum.TryParse<LocationType>(locationStr, out var location))
            {
                Debug.LogWarning($"[PlacementCommand] LocationType '{locationStr}' は存在しません。");
                return;
            }



            // Nodeが存在するか
            if(!string.IsNullOrEmpty(yarnNode) && !IsValidNode(yarnNode))
            {
                Debug.LogWarning($"[PlacementCommand] Node '{yarnNode}' は存在しません。");
                return;
            }

            // PlacementInfoを構築してModelに渡す
            var info = new NPCPlacementInfo
            {
                Location = location,
                SpotName = spotName,
                YarnNode = yarnNode,
                PlacementType = NPCPlacementType.TempEvent
            };

            _instance._placementModel.SetOverridePlacement(target, info);
        }

        /// <summary>
        /// NPCの配置オーバーライドを解除し、本来のスケジュールやデフォルト位置に戻す
        /// 呼び出し例: <<npc_clear_override NPC_A>>
        /// </summary>
        [YarnCommand("npc_clear_override")]
        public static void ClearOverride(string targetStr)
        {
            if (_instance == null || _instance._placementModel == null) return;

            if (!Enum.TryParse<CharacterType>(targetStr, out var target))
            {
                Debug.LogWarning($"[PlacementCommand] CharacterType '{targetStr}' は存在しません。");
                return;
            }

            _instance._placementModel.ClearOverridePlacement(target);
        }
    }
}