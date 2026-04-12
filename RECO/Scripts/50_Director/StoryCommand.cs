using System;
using UnityEngine;
using Yarn.Unity;
using VContainer;

using RECO.Core;
using RECO.Story;

namespace RECO.Director
{
    public class StoryCommand : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private static StoryCommand _instance;
        private StoryPhaseModel _phaseModel;
        private StoryFlagModel _flagModel;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [Inject]
        public void Construct(StoryPhaseModel phaseModel, StoryFlagModel flagModel)
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _phaseModel = phaseModel;
            _flagModel = flagModel;
        }

        // ==========================================
        // Yarn Commands (状態の書き換え)
        // ==========================================

        /// <summary>
        /// ストーリーフェーズを変更する
        /// 呼び出し例: <<story_set_phase Day1_Morning>>
        /// </summary>
        [YarnCommand("story_set_phase")]
        public static void SetPhase(string phaseStr)
        {
            if (_instance == null || _instance._phaseModel == null) return;

            // 文字列から Enum (StoryPhase) への安全なパース
            if (Enum.TryParse<StoryPhase>(phaseStr, out var phase))
            {
                _instance._phaseModel.SetPhase(phase);
            }
            else
            {
                Debug.LogWarning($"[StoryCommand] StoryPhase '{phaseStr}' は存在しません。タイポの可能性があります。");
            }
        }

        /// <summary>
        /// ストーリーフラグをセットする（true または false）
        /// 呼び出し例: <<story_set_flag HasMetAlice true>>
        /// </summary>
        [YarnCommand("story_set_flag")]
        public static void SetFlag(string flagName, bool value)
        {
            if (_instance == null || _instance._flagModel == null) return;

            // 存在チェックやエラー出しは StoryFlagModel 側でやってくれるのでそのまま渡す
            _instance._flagModel.SetFlag(flagName, value);
        }

        // ==========================================
        // Yarn Functions (Yarn側の if文 などで使うための判定用)
        // ==========================================

        /// <summary>
        /// 現在のフェーズが指定したものと一致するかチェックする
        /// 呼び出し例 (Yarn): <<if story_check_phase("Day1_Morning")>>
        /// </summary>
        [YarnFunction("story_check_phase")]
        public static bool CheckPhase(string phaseStr)
        {
            if (_instance == null || _instance._phaseModel == null) return false;

            if (Enum.TryParse<StoryPhase>(phaseStr, out var phase))
            {
                // CurrentPhase は ReactiveProperty なので .CurrentValue で現在の値を取る
                return _instance._phaseModel.CurrentPhase.CurrentValue == phase;
            }

            Debug.LogWarning($"[StoryCommand] StoryPhase '{phaseStr}' は存在しません。");
            return false;
        }

        /// <summary>
        /// 特定のフラグが立っているか(trueか)チェックする
        /// 呼び出し例 (Yarn): <<if story_check_flag("HasMetAlice")>>
        /// </summary>
        [YarnFunction("story_check_flag")]
        public static bool CheckFlag(string flagName)
        {
            if (_instance == null || _instance._flagModel == null) return false;

            // CheckFlag の内部で Typo チェックもやってくれる
            return _instance._flagModel.CheckFlag(flagName);
        }
    }
}