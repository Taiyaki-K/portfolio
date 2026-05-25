using RECO.Core;
using RECO.Location;
using System.Reflection; // リフレクション用
using UnityEditor;
using UnityEngine;

namespace RECO.DevTools.Editor
{
    public class LocationAutoSetupTool
    {
        [MenuItem("RECO Tools/RECO/Setup All Locations")]
        public static void SetupLocations()
        {
            int updatedCount = 0;
            int errorCount = 0;

            // 1. シーン内のすべての MonoBehaviour を取得
            var allMonoBehaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            // 2. すべてのコンポーネントのフィールドを調べる
            foreach (var mb in allMonoBehaviours)
            {
                if (mb == null) continue;

                var type = mb.GetType();
                // public, private 問わずすべてのインスタンス変数を取得
                var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                foreach (var field in fields)
                {
                    // 3. [AutoLocationSetup] 属性がついているかチェック
                    var attribute = field.GetCustomAttribute<AutoLocationSetupAttribute>();
                    if (attribute != null)
                    {
                        // 属性がついていたら処理を実行
                        if (TrySetLocationToField(mb, field))
                        {
                            updatedCount++;
                        }
                        else
                        {
                            errorCount++;
                        }
                    }
                }
            }

            // 変更があった場合はシーンを保存対象にマーク
            if (updatedCount > 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            }

            Debug.Log($"[LocationAutoSetup] 処理完了！ 正常確認/更新: {updatedCount}件, エラー: {errorCount}件");
        }

        /// <summary>
        /// フィールドに LocationType を設定する。失敗したら false を返し、エラーログを出す。
        /// </summary>
        private static bool TrySetLocationToField(MonoBehaviour target, FieldInfo field)
        {
            // 【エラー判定1】 親の LocationIdentifier が見つからない
            var identifier = target.GetComponentInParent<LocationIdentifier>();
            if (identifier == null)
            {
                Debug.LogError($"[AutoLocation Error] {target.gameObject.name} の親階層に LocationIdentifier が見つかりません！親にアタッチしてください。", target.gameObject);
                return false;
            }

            // 【エラー判定2】 属性を付けた変数が LocationType 型ではない
            if (field.FieldType != typeof(LocationType))
            {
                Debug.LogError($"[AutoLocation Error] {target.gameObject.name} の変数 '{field.Name}' は LocationType ではありません！", target.gameObject);
                return false;
            }

            // SerializedObject を使って安全に値を書き換える
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field.Name);

            if (prop != null)
            {
                int currentVal = prop.intValue;
                int targetVal = (int)identifier.LocationType;

                // 値が違う場合のみ上書きして適用
                if (currentVal != targetVal)
                {
                    prop.intValue = targetVal;
                    so.ApplyModifiedProperties();
                }

                return true; // 更新成功（または既に正しい値が入っていた）
            }
            else
            {
                // 【エラー判定3】 変数が SerializeField されていない（Unityに保存されない状態）
                Debug.LogError($"[AutoLocation Error] {target.gameObject.name} の変数 '{field.Name}' に [SerializeField] が付いていません！", target.gameObject);
                return false;
            }
        }
    }
}