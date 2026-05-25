using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Sirenix.OdinInspector;

namespace RECO.DevTools.Editor
{
    public static class EditorDropdownUtility
    {
        /// <summary>
        /// シーン内の指定したコンポーネントをすべて取得し、ドロップダウン用のリストを返す
        /// </summary>
        public static IEnumerable<ValueDropdownItem<T>> GetAllInScene<T>() where T : Component // GameObjectにアタッチできるものの親
        {
            var list = new List<ValueDropdownItem<T>>
        {
            new ValueDropdownItem<T>("--- None (設定なし) ---", null)
        };

            var objects = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OrderBy(c => c.gameObject.name);

            foreach (var obj in objects)
            {
                list.Add(new ValueDropdownItem<T>(obj.gameObject.name, obj));
            }

            return list;
        }
    }
}