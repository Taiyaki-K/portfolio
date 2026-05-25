using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Sirenix.OdinInspector;

using RECO.Core;
using RECO.Location;

namespace RECO.DevTools.Editor
{
    public static class LocationSpotHelper
    {
        /// <summary>
        /// 開いているシーンから全検索して引数で指定されたLocationにあるSpotをすべて集める
        /// </summary>
        public static IEnumerable<ValueDropdownItem<string>> GetSpotsForLocation(LocationType location)
        {
            var list = new List<ValueDropdownItem<string>>();

            list.Add(new ValueDropdownItem<string>("--- None (指定なし) ---", ""));

            // 重複チェック用のHashSet
            var spots = new HashSet<string>();

            // シーン内の全ての LocationRoot を取得
            var roots = Object.FindObjectsByType<LocationSpotRoot>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            // 該当するLocationTypeのSpotNameを収集
            foreach (var root in roots)
            {
                if (root.LocationType == location)
                {
                    foreach (var point in root.SpawnPoints)
                    {
                        if (!string.IsNullOrEmpty(point.SpotName))
                        {
                            spots.Add(point.SpotName);
                        }
                    }
                }
            }

            // アルファベット順にソートし、Odin用のItemに変換してリストに追加
            var sortedSpots = spots.OrderBy(s => s);
            foreach (var spot in sortedSpots)
            {
                list.Add(new ValueDropdownItem<string>(spot, spot));
            }

            return list;
        }
    }
}