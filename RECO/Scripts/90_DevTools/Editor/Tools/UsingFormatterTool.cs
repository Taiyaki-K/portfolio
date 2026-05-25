using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace RECO.DevTools.Editor
{
    public class UsingFormatterTool : EditorWindow
    {
        private const string RootNamespace = "RECO";

        // 強制的に追加したいNamespace
        private static readonly string[] RequiredNamespaces = new[]
        {
        "RECO.Core",
        // "Cysharp.Threading.Tasks", // 必要に応じてコメントアウト解除
        // "R3",
    };

        [MenuItem("RECO Tools/RECO/Format Usings (Add & Sort)")]
        public static void Format()
        {
            string selectedPath = EditorUtility.OpenFolderPanel("Select Scripts Folder", Application.dataPath, "Scripts");
            if (string.IsNullOrEmpty(selectedPath)) return;

            if (!EditorUtility.DisplayDialog("確認",
                $"対象フォルダ: {selectedPath}\n\n" +
                $"・不足しているusing ({string.Join(", ", RequiredNamespaces)}) を追加\n" +
                $"・System -> Unity -> Plugins -> Project -> Alias の順に整列\n" +
                $"・グループ間に空行を挿入\n\n" +
                $"実行しますか？",
                "実行", "キャンセル"))
            {
                return;
            }

            var files = Directory.GetFiles(selectedPath, "*.cs", SearchOption.AllDirectories);
            int count = 0;

            try
            {
                AssetDatabase.StartAssetEditing(); // インポートを抑制して高速化
                foreach (var file in files)
                {
                    // 自動生成コードなどは除外するガードをここに入れると良い
                    if (ProcessFile(file))
                    {
                        count++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.Refresh();
            }

            Debug.Log($"[UsingFormatter] 完了: {count}個のファイルを整形しました。");
        }

        private static bool ProcessFile(string filePath)
        {
            string originalContent = File.ReadAllText(filePath);
            var lines = File.ReadAllLines(filePath).ToList();

            // ファイル名やパスから自身のNamespace推測が必要ならここで判定
            // 例: RECO.Coreフォルダ内のファイルには RECO.Core を足さない
            bool isCoreFolder = filePath.Replace("\\", "/").Contains("/_Core/") ||
                                filePath.Replace("\\", "/").Contains("/RECO.Core/");

            // --- 1. 既存のusing抽出と、コード本文の分離 ---
            var usings = new HashSet<string>();
            var bodyLines = new List<string>();
            var headerLines = new List<string>(); // usingより前のコメントやdefine

            bool hasReachedCode = false;
            bool isInCommentBlock = false; // /* ... */ 対応用（簡易）

            // 正規表現: 行頭が using で始まり、末尾が ; で終わる（コメント等は含まない）
            // ただし using (var x = ...) のようなステートメントは除外
            var usingRegex = new Regex(@"^\s*using\s+(static\s+)?[A-Za-z0-9_=\.]+\s*;\s*$");

            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i];
                string trimmed = line.Trim();

                // 簡易的なコメントブロック判定（厳密ではないが実用レベル）
                if (trimmed.StartsWith("/*")) isInCommentBlock = true;
                if (trimmed.EndsWith("*/")) isInCommentBlock = false;

                if (hasReachedCode)
                {
                    bodyLines.Add(line);
                    continue;
                }

                // まだコード本体（namespace宣言やclass宣言）に到達していない
                if (!isInCommentBlock && usingRegex.IsMatch(line))
                {
                    // using行ならリストに追加（空白正規化）
                    // "using   System;" -> "using System;"
                    string normalized = Regex.Replace(trimmed, @"\s+", " ");
                    usings.Add(normalized);
                }
                else if (string.IsNullOrWhiteSpace(line))
                {
                    // 空行は無視（後で再構築する際に、ヘッダーとusingの間、usingと本文の間を調整する）
                }
                else
                {
                    // defineやファイルヘッダコメントなど
                    // これらが namespace や class 定義より前に来ている場合はヘッダー扱い
                    if (trimmed.StartsWith("namespace") || trimmed.StartsWith("public") || trimmed.StartsWith("class") || trimmed.StartsWith("["))
                    {
                        hasReachedCode = true;
                        bodyLines.Add(line);
                    }
                    else
                    {
                        headerLines.Add(line);
                    }
                }
            }

            // --- 2. 必須usingの追加 ---
            foreach (var req in RequiredNamespaces)
            {
                if (isCoreFolder && req == "RECO.Core") continue;
                string statement = $"using {req};";
                if (!usings.Contains(statement))
                {
                    usings.Add(statement);
                }
            }

            if (usings.Count == 0) return false;

            // --- 3. ソートとグループ化 ---
            string formattedBlock = GenerateSortedBlock(usings);

            // --- 4. ファイル再構築 ---
            var sb = new StringBuilder();

            // ヘッダー（defineやライセンスコメント）
            foreach (var h in headerLines) sb.AppendLine(h);

            // ヘッダーがあるなら1行空ける（好みで調整）
            if (headerLines.Count > 0) sb.AppendLine();

            // usingブロック
            sb.Append(formattedBlock);

            // コード本文との間に1行空ける
            sb.AppendLine();

            // 本文（冒頭の無駄な空行は削除済みだが、念のためTrimStart的な処理を入れても良い）
            foreach (var b in bodyLines) sb.AppendLine(b);

            string newContent = sb.ToString();

            // 末尾の改行コードなどを統一して比較
            if (originalContent.Trim() == newContent.Trim()) return false;

            File.WriteAllText(filePath, newContent, new UTF8Encoding(true));
            return true;
        }

        private static string GenerateSortedBlock(HashSet<string> usings)
        {
            // グループ定義
            var groups = new List<string>[5];
            for (int i = 0; i < 5; i++) groups[i] = new List<string>();

            // 0: System系
            // 1: Unity系
            // 2: プラグイン系 (その他)
            // 3: プロジェクト (RECO)
            // 4: エイリアス (using X = Y;)

            foreach (var u in usings)
            {
                if (u.Contains("="))
                {
                    groups[4].Add(u); // エイリアス
                    continue;
                }

                // "using " を除去して判定
                string ns = u.Replace("using ", "").Replace("static ", "").TrimStart();

                if (ns.StartsWith("System"))
                {
                    groups[0].Add(u);
                }
                else if (ns.StartsWith("UnityEngine") || ns.StartsWith("UnityEditor"))
                {
                    groups[1].Add(u);
                }
                else if (ns.StartsWith(RootNamespace))
                {
                    groups[3].Add(u);
                }
                else
                {
                    groups[2].Add(u); // R3, VContainer, etc...
                }
            }

            var sb = new StringBuilder();

            for (int i = 0; i < groups.Length; i++)
            {
                var group = groups[i];
                if (group.Count == 0) continue;

                // グループ内ソート（アルファベット順、ただし長さ順も考慮するとより綺麗だが今回は標準ソート）
                group.Sort((a, b) =>
                {
                    // SystemそのものをSystem.Collectionsより上にしたい場合などの微調整
                    return string.Compare(a, b, StringComparison.Ordinal);
                });

                foreach (var line in group)
                {
                    sb.AppendLine(line);
                }

                // グループの区切りに空行を入れる（最後のグループの後には入れない処理は呼び出し元で行うが、ここではブロック間のみ）
                // 次のグループが存在するか確認して空行を入れる
                bool hasNextGroup = false;
                for (int j = i + 1; j < groups.Length; j++)
                {
                    if (groups[j].Count > 0) { hasNextGroup = true; break; }
                }

                if (hasNextGroup) sb.AppendLine();
            }

            return sb.ToString();
        }
    }
}