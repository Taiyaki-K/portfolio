using RECO.Character;
using RECO.Core;
using RECO.Location;

using System.Collections.Generic;
using UnityEngine;
using VContainer.Unity;
using VContainer;

namespace RECO.NPC
{
    public class NPCSpawner : INPCSpawner
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly NPCAssetRegistry _assetRegistry;
        private readonly LocationSpotManager _locationManager;
        private readonly Dictionary<CharacterType, GameObject> _spawnedInstances = new(); // 重複管理用の辞書

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public NPCSpawner(
            NPCAssetRegistry assetRegistry,
            LocationSpotManager locationManager)
        {
            _assetRegistry = assetRegistry;
            _locationManager = locationManager;
        }

        public void Spawn(CharacterType type, LocationType location, string spotName)
        {
            // 1. 重複チェック
            if (_spawnedInstances.ContainsKey(type))
            {
                Debug.LogError($"キャラクターのPrefabを複数出現させようとしています");
                return;
            }

            // 2. Prefab取得
            var prefab = _assetRegistry.GetPrefab(type);
            if (prefab == null)
            {
                Debug.LogError($"キャラクターのPrefabが登録されていません");
                return;
            }

            // 3. 場所取得
            var root = _locationManager.GetRoot(location);
            if (root == null)
            {
                Debug.LogError($"指定のNPCLocationRootが存在しません");
                return;
            }

            Debug.Log($"{type},{location},{spotName}");

            var spawnPoint = root.GetSpawnPoint(spotName);

            // 4. 生成 (Instantiate)
            var instance = Object.Instantiate(prefab, spawnPoint.position, Quaternion.identity);

            // 5. 向きの設定 (Facade経由でMovementModelに伝える)
            // プレハブに付いている LifetimeScope から Facade を取得して向きをセット
            if (instance.TryGetComponent<LifetimeScope>(out var scope))
            {
                var facade = scope.Container.Resolve<ICharacterFacade>();

                Vector2 direction = spawnPoint.up;
                facade.SetDirection(direction);
            }

            // 6. 管理リストに追加
            _spawnedInstances.Add(type, instance);
        }

        /// <summary>
        /// 指定したキャラだけを消去する
        /// </summary>
        public void Despawn(CharacterType type)
        {
            if (_spawnedInstances.TryGetValue(type, out var instance))
            {
                if (instance != null) Object.Destroy(instance);
                _spawnedInstances.Remove(type);
            }
            else
            {
                Debug.LogError($"指定のCharacterTypeの複製がフィールド上に存在しません：{type}");
            }
        }

        /// <summary>
        /// すべてのNPCインスタンスを消去
        /// </summary>
        public void ClearAll()
        {
            foreach (var instance in _spawnedInstances.Values)
            {
                if (instance != null) Object.Destroy(instance);
            }
            _spawnedInstances.Clear();
        }
    }
}