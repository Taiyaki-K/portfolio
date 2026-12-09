using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using UnityEditor;
using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// <c>AppCore/_Template*</c> のテンプレのフォルダを丸ごとコピーして、<c>MiniGames/&lt;ゲーム名&gt;/</c> に新しいミニゲーム一式を作る処理
    /// (メニュー「Party/New Mini Game...」の本体)。
    /// <list type="number">
    /// <item><description>テンプレのフォルダを <c>AssetDatabase.CopyAsset</c> でコピーする(コピーした各ファイルには新しいGUIDが付く)。</description></item>
    /// <item><description>コピー後のファイル名の、テンプレ名の部分(<c>Template3D</c> など)を新しいゲーム名に置き換える(<c>Template3DGame.cs</c> → <c>ShootingGame.cs</c>)。</description></item>
    /// <item><description>コピーしたファイルの中身を書き換える。クラス名・名前空間・オブジェクト名のテンプレ名を新しいゲーム名にし、
    /// シーンやPrefabが「テンプレの元ファイル」を指しているGUIDを「コピーしたファイル」のGUIDへ付け替える。
    /// 付け替えるのは、テンプレのフォルダの中にあったファイルだけ。フォルダの外(HUD、BackgroundCanvas、PlayerCharacterBase など)は、共有のまま元を指し続ける。</description></item>
    /// <item><description>コピーした <see cref="MiniGameDefinition"/> に、表示名とシーン名を設定する。</description></item>
    /// </list>
    /// 途中で失敗したら、作りかけのフォルダを削除して元に戻す。
    /// </summary>
    internal static class MiniGameTemplateCopier
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        /// <summary>新しいミニゲームを作る場所(この直下に <c>&lt;ゲーム名&gt;/</c> ができる)。</summary>
        public const string MiniGamesRoot = "Assets/_Project/MiniGames";

        /// <summary>テンプレのフォルダを探す場所(この直下の <see cref="TemplateFolderPrefix"/> で始まるフォルダがテンプレになる)。</summary>
        public const string TemplatesRoot = "Assets/_Project/AppCore";

        public const string TemplateFolderPrefix = "_Template";

        private const string TemplateNamePrefix = "Template";
        private const string RootNamespace = "Party";
        private const string AssetPathSeparator = "/";
        private const char FolderPrefixChar = '_';
        private const string MetaExtension = ".meta";
        private const string ScriptExtension = ".cs";
        private const string YamlHeader = "%YAML";
        private const string GuidPrefix = "guid: ";
        private const string GameNameFieldName = "_gameName";
        private const string SceneNameFieldName = "_sceneName";
        private const string MiniGameDefinitionFilter = "t:MiniGameDefinition";
        private const string SceneFilter = "t:Scene";

        // 名前の一部としてテンプレ名が現れる箇所だけを置き換えるための境界。
        // 直前が英数字・アンダースコアでなく、直後が数字・小文字でない場合だけ一致させる
        // (Template は Template3D や Templates の一部に誤って一致しない。TemplateGame や Template_Player には一致する)。
        private const string TokenBoundaryBefore = "(?<![A-Za-z0-9_])";
        private const string TokenBoundaryAfter = "(?![0-9a-z])";

        private static readonly Regex GameNamePattern = new("^[A-Z][A-Za-z0-9]*$");
        private static readonly Regex GuidPattern = new(GuidPrefix + "([0-9a-f]{32})");
        private static readonly string[] YamlExtensions =
        {
            ".unity", ".prefab", ".asset", ".controller", ".overridecontroller", ".anim", ".mat",
        };

        private static string _projectRoot;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        private static string ProjectRoot
        {
            get
            {
                _projectRoot ??= Directory.GetParent(Application.dataPath).FullName.Replace('\\', '/');
                return _projectRoot;
            }
        }

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary><see cref="TemplatesRoot"/> 直下にある、<c>_Template</c> で始まるフォルダ(テンプレ)のアセットパスを返す。</summary>
        public static string[] FindTemplateFolders()
        {
            return AssetDatabase.GetSubFolders(TemplatesRoot)
                .Where(path => Path.GetFileName(path).StartsWith(TemplateFolderPrefix))
                .ToArray();
        }

        /// <summary>テンプレのフォルダ名から、先頭の <c>_</c> を除いた名前(<c>_Template3D</c> → <c>Template3D</c>)を返す。ファイル名やクラス名の置き換え元になる。</summary>
        public static string GetTemplateToken(string templateFolder)
        {
            return Path.GetFileName(templateFolder).TrimStart(FolderPrefixChar);
        }

        /// <summary>ゲーム名として使えるかを確認する。使えるなら null、使えないなら理由の文章を返す。</summary>
        public static string Validate(string gameName)
        {
            if (string.IsNullOrEmpty(gameName)) return "ゲーム名を入力してください。";
            if (!GameNamePattern.IsMatch(gameName)) return "ゲーム名は半角英数字で、先頭は大文字の英字にしてください(例: Shooting)。";
            if (gameName.StartsWith(TemplateNamePrefix)) return $"{TemplateNamePrefix} で始まる名前は、テンプレートと紛らわしいので使えません。";

            string gameFolder = GetGameFolder(gameName);
            if (Directory.Exists(ToAbsolutePath(gameFolder))) return $"{gameFolder} がすでにあります。";

            string targetNamespace = GetNamespace(gameName);
            if (NamespaceExists(targetNamespace)) return $"名前空間 {targetNamespace} がすでにあります。";

            return null;
        }

        public static string GetGameFolder(string gameName)
        {
            return MiniGamesRoot + AssetPathSeparator + gameName;
        }

        public static string GetNamespace(string gameName)
        {
            return RootNamespace + "." + gameName;
        }

        /// <summary>
        /// テンプレをコピーして、新しいミニゲームのフォルダを作り、そのアセットパスを返す。
        /// 失敗したら作りかけのフォルダを削除して、例外をそのまま投げる。
        /// </summary>
        /// <param name="templateFolder">コピー元のテンプレのフォルダ(<c>Assets/_Project/AppCore/_Template3D</c> など)。</param>
        /// <param name="gameName">新しいゲーム名(半角英数字)。フォルダ名・名前空間・クラス名・シーン名の元になる。</param>
        /// <param name="displayName"><see cref="MiniGameDefinition"/> に入れる、画面に出る表示名。</param>
        public static string Create(string templateFolder, string gameName, string displayName)
        {
            string error = Validate(gameName);
            if (error != null) throw new InvalidOperationException(error);
            if (!AssetDatabase.IsValidFolder(templateFolder))
            {
                throw new InvalidOperationException($"テンプレのフォルダが見つかりません: {templateFolder}");
            }

            string newFolder = GetGameFolder(gameName);
            string token = GetTemplateToken(templateFolder);

            // コピーの途中で再コンパイル(ドメインのリロード)が走ると、処理が途中で途切れるため、終わるまで止めておく。
            EditorApplication.LockReloadAssemblies();
            try
            {
                if (!AssetDatabase.CopyAsset(templateFolder, newFolder))
                {
                    throw new InvalidOperationException($"{templateFolder} を {newFolder} へコピーできませんでした。");
                }

                Dictionary<string, string> guidMap = BuildGuidMap(templateFolder, newFolder);
                RenameCopiedAssets(newFolder, token, gameName);
                RewriteCopiedAssets(newFolder, token, gameName, guidMap);
                AssetDatabase.Refresh();
                ApplyDefinition(newFolder, gameName, displayName);
                return newFolder;
            }
            catch
            {
                AssetDatabase.DeleteAsset(newFolder);
                throw;
            }
            finally
            {
                EditorApplication.UnlockReloadAssemblies();
            }
        }

        /// <summary>
        /// 「テンプレの元ファイルのGUID → コピーしたファイルのGUID」の対応表を作る。
        /// コピー直後(名前を変える前)に作り、フォルダの中の相対パスが同じファイル同士を対応させる。
        /// </summary>
        private static Dictionary<string, string> BuildGuidMap(string templateFolder, string newFolder)
        {
            Dictionary<string, string> guidMap = new();

            // コピーしたファイルにGUIDが付くのを確実にしてから、対応表を作る。
            AssetDatabase.Refresh();

            foreach (string oldPath in GetAssetFiles(templateFolder))
            {
                string oldGuid = AssetDatabase.AssetPathToGUID(oldPath);
                if (string.IsNullOrEmpty(oldGuid)) continue;

                string newPath = newFolder + oldPath.Substring(templateFolder.Length);
                string newGuid = AssetDatabase.AssetPathToGUID(newPath);
                if (string.IsNullOrEmpty(newGuid))
                {
                    // 対応表から漏れると、コピーしたシーンが元のファイルを指したまま気づかれないため、ここで止める。
                    throw new InvalidOperationException($"コピーした {newPath} のGUIDを取得できませんでした。");
                }

                guidMap[oldGuid] = newGuid;
            }

            return guidMap;
        }

        /// <summary>
        /// コピーしたフォルダの中で、名前にテンプレ名を含むファイルとフォルダの名前を、ゲーム名に変える。
        /// 親フォルダの名前が先に変わると子のパスが変わってしまうため、深い階層から順に変える。
        /// 名前を変えてもGUIDは変わらないので、先に作った対応表はそのまま使える。
        /// </summary>
        private static void RenameCopiedAssets(string newFolder, string token, string gameName)
        {
            Regex tokenRegex = CreateTokenRegex(token);

            IEnumerable<string> paths = GetAssetFiles(newFolder)
                .Concat(GetAssetFolders(newFolder))
                .OrderByDescending(path => path.Count(character => character == AssetPathSeparator[0]));

            foreach (string path in paths)
            {
                if (string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path))) continue;

                string currentName = AssetDatabase.IsValidFolder(path)
                    ? Path.GetFileName(path)
                    : Path.GetFileNameWithoutExtension(path);
                string newName = tokenRegex.Replace(currentName, gameName);
                if (newName == currentName) continue;

                string renameError = AssetDatabase.RenameAsset(path, newName);
                if (!string.IsNullOrEmpty(renameError))
                {
                    throw new InvalidOperationException($"{path} の名前を {newName} に変えられませんでした: {renameError}");
                }
            }
        }

        /// <summary>
        /// コピーしたファイルの中身を書き換える。スクリプトは、クラス名と名前空間のテンプレ名をゲーム名にする。
        /// シーン・Prefab・ScriptableObjectなどのYAMLは、それに加えて、GUIDをコピーしたファイルのものへ付け替える。
        /// 文字コード(BOMの有無)と改行は、元のまま保つ。
        /// </summary>
        private static void RewriteCopiedAssets(
            string newFolder, string token, string gameName, IReadOnlyDictionary<string, string> guidMap)
        {
            Regex tokenRegex = CreateTokenRegex(token);

            foreach (string path in GetAssetFiles(newFolder))
            {
                string extension = Path.GetExtension(path).ToLowerInvariant();
                bool isScript = extension == ScriptExtension;
                bool isYamlExtension = YamlExtensions.Contains(extension);
                if (!isScript && !isYamlExtension) continue;

                string absolutePath = ToAbsolutePath(path);
                byte[] bytes = File.ReadAllBytes(absolutePath);
                byte[] preamble = Encoding.UTF8.GetPreamble();
                bool hasBom = bytes.Length >= preamble.Length && bytes.Take(preamble.Length).SequenceEqual(preamble);
                int textStart = hasBom ? preamble.Length : 0;
                string text = Encoding.UTF8.GetString(bytes, textStart, bytes.Length - textStart);

                // YAMLの形式で保存されていない(バイナリの)ファイルは、壊さないよう触らない。
                if (!isScript && !text.StartsWith(YamlHeader)) continue;

                string rewritten = tokenRegex.Replace(text, gameName);
                if (!isScript)
                {
                    rewritten = GuidPattern.Replace(rewritten, match =>
                        guidMap.TryGetValue(match.Groups[1].Value, out string newGuid) ? GuidPrefix + newGuid : match.Value);
                }

                if (rewritten == text) continue;

                File.WriteAllText(absolutePath, rewritten, new UTF8Encoding(hasBom));
            }
        }

        /// <summary>コピーした <see cref="MiniGameDefinition"/> に、表示名と、本編シーンの名前を設定する。</summary>
        private static void ApplyDefinition(string newFolder, string gameName, string displayName)
        {
            string[] definitionGuids = AssetDatabase.FindAssets(MiniGameDefinitionFilter, new[] { newFolder });
            if (definitionGuids.Length == 0)
            {
                Debug.LogWarning($"[MiniGameTemplateCopier] {newFolder} に MiniGameDefinition が見つかりません。手動で作成してください。");
                return;
            }

            string[] sceneGuids = AssetDatabase.FindAssets(SceneFilter, new[] { newFolder });
            string sceneName = sceneGuids.Length == 1
                ? Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(sceneGuids[0]))
                : gameName;

            foreach (string definitionGuid in definitionGuids)
            {
                string definitionPath = AssetDatabase.GUIDToAssetPath(definitionGuid);
                MiniGameDefinition definition = AssetDatabase.LoadAssetAtPath<MiniGameDefinition>(definitionPath);
                if (definition == null) continue;

                SerializedObject serializedDefinition = new(definition);
                serializedDefinition.FindProperty(GameNameFieldName).stringValue = displayName;
                serializedDefinition.FindProperty(SceneNameFieldName).stringValue = sceneName;
                serializedDefinition.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(definition);
            }

            AssetDatabase.SaveAssets();
        }

        private static bool NamespaceExists(string targetNamespace)
        {
            string nestedPrefix = targetNamespace + ".";
            return typeof(MiniGameBase).Assembly.GetTypes().Any(type =>
                type.Namespace != null && (type.Namespace == targetNamespace || type.Namespace.StartsWith(nestedPrefix)));
        }

        private static Regex CreateTokenRegex(string token)
        {
            return new Regex(TokenBoundaryBefore + Regex.Escape(token) + TokenBoundaryAfter);
        }

        /// <summary>フォルダの中のすべてのファイル(.meta を除く)のアセットパスを返す。</summary>
        private static List<string> GetAssetFiles(string folderAssetPath)
        {
            List<string> result = new();
            foreach (string file in Directory.GetFiles(ToAbsolutePath(folderAssetPath), "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(MetaExtension)) continue;

                result.Add(ToAssetPath(file));
            }

            return result;
        }

        /// <summary>フォルダの中のすべてのサブフォルダのアセットパスを返す。</summary>
        private static List<string> GetAssetFolders(string folderAssetPath)
        {
            List<string> result = new();
            foreach (string directory in Directory.GetDirectories(ToAbsolutePath(folderAssetPath), "*", SearchOption.AllDirectories))
            {
                result.Add(ToAssetPath(directory));
            }

            return result;
        }

        private static string ToAbsolutePath(string assetPath)
        {
            return ProjectRoot + AssetPathSeparator + assetPath;
        }

        private static string ToAssetPath(string absolutePath)
        {
            string normalized = absolutePath.Replace('\\', '/');
            return normalized.Substring(ProjectRoot.Length + AssetPathSeparator.Length);
        }
    }
}
