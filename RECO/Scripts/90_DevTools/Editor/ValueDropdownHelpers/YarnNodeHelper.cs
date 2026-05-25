using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using Yarn.Unity;
using RECO.Core;

namespace RECO.DevTools.Editor
{
    public static class YarnNodeHelper
    {
        public static IEnumerable<ValueDropdownItem<string>> GetAllNodeNames()
        {
            var list = new List<ValueDropdownItem<string>>();

            // デフォルト（指定なし）の選択肢を追加
            list.Add(new ValueDropdownItem<string>("--- None (指定なし) ---", ""));

            // Assets内のYarnProjectをすべて取得
            var projects = EditorAssetUtility.FindAndLoadAssets<YarnProject>();

            // 単一チェック
            if (projects.Count == 0)
            {
                list.Add(new ValueDropdownItem<string>("Error: YarnProjectが存在しません", ""));
                return list;
            }
            else if (projects.Count >= 2)
            {
                list.Add(new ValueDropdownItem<string>("Error: YarnProjectが複数存在します", ""));
                return list;
            }

            var project = projects[0];

            if (project != null && project.Program != null)
            {
                // ノード名のリストを取得してソート
                var nodes = project.NodeNames.OrderBy(n => n);

                foreach (var node in nodes)
                {
                    list.Add(new ValueDropdownItem<string>(node, node));
                }
            }

            return list;
        }
    }
}