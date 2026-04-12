using RECO.Character;
using RECO.Core;
using RECO.Location;
using System;
using UnityEngine;
using VContainer;
using Yarn.Unity;

namespace RECO.Director
{
    public class CharacterCommand : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private static CharacterCommand _instance; // シングルトンインスタンス
        private CharacterRegistry _registry;
        private LocationModel _locationModel;
        private LocationSpotManager _spotManager;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [Inject]
        public void Construct(
            CharacterRegistry registry,
            LocationModel locationModel,
            LocationSpotManager spotManager)
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _registry = registry;
            _locationModel = locationModel;
            _spotManager = spotManager;
        }

        /// <summary>
        /// ヘルパーメソッド
        /// Yarnから渡された文字列("up"など)をVector2に変換する
        /// </summary>
        private static Vector2 ParseDirection(string dirStr)
        {
            return dirStr.ToLower() switch
            {
                "up" => Vector2.up,
                "down" => Vector2.down,
                "left" => Vector2.left,
                "right" => Vector2.right,
                _ => Vector2.zero
            };
        }

        // ==========================================
        // Yarn Commands
        // ==========================================
        
        // 呼び出し例: <<character_walk Player right>>
        [YarnCommand("character_walk")]
        public static void WalkCharacter(string target, string directionStr)
        {
            if (_instance == null || _instance._registry == null) return;
            if (!Enum.TryParse(target, out CharacterType result))
            {
                Debug.LogWarning($"[Director] CharacterType '{target}' は存在しません。");
                return;
            }
            
            _instance._registry.Get(result)?.Walk(ParseDirection(directionStr));
        }

        // 呼び出し例: <<character_stop Player>>
        [YarnCommand("character_stop")]
        public static void StopCharacter(string target)
        {
            if (_instance == null || _instance._registry == null) return;
            if (!Enum.TryParse(target, out CharacterType result))
            {
                Debug.LogWarning($"[Director] CharacterType '{target}' は存在しません。");
                return;
            }

            _instance._registry.Get(result)?.Stop();
        }

        // 呼び出し例: <<character_warp Player 10 5 down>>
        [YarnCommand("character_warp")]
        public static void WarpCharacter(string target, float x, float y, string directionStr)
        {
            if (_instance == null || _instance._registry == null) return;
            if (!Enum.TryParse(target, out CharacterType result))
            {
                Debug.LogWarning($"[Director] CharacterType '{target}' は存在しません。");
                return;
            }

            _instance._registry.Get(result)?.Warp(new Vector2(x, y), ParseDirection(directionStr));
        }


        [YarnCommand("character_warp_spot")]
        public static void WarpCharacterToSpot(string target, string spotName)
        {
            if (_instance == null || _instance._registry == null || _instance._spotManager == null) return;

            if (!Enum.TryParse(target, out CharacterType result))
            {
                Debug.LogWarning($"[Director] CharacterType '{target}' は存在しません。");
                return;
            }

            // 1. 現在のロケーションを取得
            var currentLoc = _instance._locationModel.CurrentLocation.CurrentValue;

            // 2. ロケーションの Root を取得
            var root = _instance._spotManager.GetRoot(currentLoc);
            if (root == null)
            {
                Debug.LogWarning($"[Director] ロケーション '{currentLoc}' の Root が見つかりません。");
                return;
            }

            // 3. SpotName から Transform (位置・向き) を取得
            Transform spotTrans = root.GetSpawnPoint(spotName);
            if (spotTrans == null) return;

            _instance._registry.Get(result)?.Warp(spotTrans.position, spotTrans.up);
        }

        // 呼び出し例: <<character_set_dir NPC_B left>>
        [YarnCommand("character_set_dir")]
        public static void SetDirectionCharacter(string target, string directionStr)
        {
            if (_instance == null || _instance._registry == null) return;
            if (!Enum.TryParse(target, out CharacterType result))
            {
                Debug.LogWarning($"[Director] CharacterType '{target}' は存在しません。");
                return;
            }

            _instance._registry.Get(result)?.SetDirection(ParseDirection(directionStr));
        }

        // 呼び出し例: <<character_acting Player Idle>>
        [YarnCommand("character_acting")]
        public static void PlayActingCharacter(string target, string stateName)
        {
            if (_instance == null || _instance._registry == null) return;
            if (!Enum.TryParse(target, out CharacterType result))
            {
                Debug.LogWarning($"[Director] CharacterType '{target}' は存在しません。");
                return;
            }

            _instance._registry.Get(result)?.PlayActingFireAndForget(stateName);
        }
    }
}