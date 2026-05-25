using RECO.Core;
using RECO.Story;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using System.Linq;

namespace RECO.DevTools.Editor
{
    public static class FlagHelper
    {
        public static IEnumerable<ValueDropdownItem<string>> GetAllFlagKeys()
        {
            var list = new List<ValueDropdownItem<string>>();

            // AssetsないからFlagDatabase型のSOを全取得
            List<FlagDatabase> databases = EditorAssetUtility.FindAndLoadAssets<FlagDatabase>();

            // 単一チェック
            if (databases.Count == 0)
            {
                list.Add(new ValueDropdownItem<string>("Error: FlagDatabaseが存在しません", ""));
                return list;
            }
            else if (databases.Count >= 2)
            {
                list.Add(new ValueDropdownItem<string>("Error: FlagDatabaseが複数存在します", ""));
                return list;
            }

            return databases[0].Flags.Select(f => new ValueDropdownItem<string>(f.FullKey, f.FullKey));
        }
    }
}