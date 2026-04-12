#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace RECO.Core
{
    /// <summary>
    /// 全モジュールのエディタ拡張から使い回せる共通ユーティリティ
    /// </summary>
    public static class EditorAssetUtility
    {
        /// <summary>
        /// Assetsフォルダ内にある型TのファイルをListにして返す関数
        /// </summary>
        public static List<T> FindAndLoadAssets<T>() where T : ScriptableObject
        {
            var list = new List<T>();
            var guids = UnityEditor.AssetDatabase.FindAssets($"t:{typeof(T).Name}");

            foreach (var guid in guids)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) list.Add(asset);
            }

            return list;
        }
    }
}
#endif