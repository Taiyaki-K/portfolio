using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Party.AppCore
{
    /// <summary>
    /// C#のソースを文字列として読み、「このメソッドの中(から呼ぶメソッド)で○○()が呼ばれているか」などを調べる簡易な解析。
    /// 構文木は作らず、コメントと文字列を消したうえで正規表現と波括弧の対応で判定するため、見つけられるのは次の範囲に限られる。
    /// <list type="bullet">
    /// <item>同じファイルの中に書かれたメソッド(別ファイルや別クラスに処理を移していると、たどれない)。</item>
    /// <item>名前が同じメソッドは、引数が違っても(オーバーロードも)すべて調べる。</item>
    /// <item>条件分岐の中でしか呼ばれない場合も「呼んでいる」とみなす。</item>
    /// </list>
    /// Editor専用で、検査ウィンドウの「書いてあるか」の確認にだけ使う。実際に呼ばれたかどうかは、Play中に <see cref="ContractGuard"/> が判定する。
    /// </summary>
    internal static class ScriptSourceAnalyzer
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary><see cref="CanReach"/> の結果。</summary>
        public enum ReachResult
        {
            /// <summary>出発のメソッドの定義が、このソースに見つからなかった。</summary>
            MethodNotFound,

            /// <summary>出発のメソッドから、目的のメソッドの呼び出しにたどり着ける。</summary>
            Reached,

            /// <summary>出発のメソッドから、目的のメソッドの呼び出しにたどり着けない。</summary>
            NotReached,
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        // コメントと文字列(通常 / 逐語 / 文字)。先に見つかったものが優先されるので、文字列の中の「//」はコメントと誤認されない。
        private static readonly Regex CommentsAndStrings = new(
            @"//[^\r\n]*|/\*.*?\*/|@""(?:""""|[^""])*""|""(?:\\.|[^""\\\r\n])*""|'(?:\\.|[^'\\\r\n])'",
            RegexOptions.Singleline | RegexOptions.Compiled);

        private static readonly Regex NonNewlineCharacter = new(@"[^\r\n]", RegexOptions.Compiled);

        // メソッド宣言の先頭部分: 「戻り値の型 メソッド名(引数) {」または「戻り値の型 メソッド名(引数) =>」
        private static readonly Regex MethodDeclaration = new(
            @"(?<type>[\w<>\[\],\.\?]+)\s+(?<name>[A-Za-z_]\w*)\s*\([^)]*\)\s*(?<open>\{|=>)",
            RegexOptions.Compiled);

        private static readonly Regex Call = new(@"\b(?<name>[A-Za-z_]\w*)\s*\(", RegexOptions.Compiled);

        // メソッド名の位置に現れても、メソッド呼び出し・宣言ではないもの。
        private static readonly HashSet<string> NonMethodWords = new()
        {
            "if", "for", "foreach", "while", "switch", "catch", "using", "lock", "return", "new", "typeof", "nameof",
            "sizeof", "default", "await", "throw", "else", "in", "is", "as", "case", "yield", "fixed", "checked", "unchecked",
        };

        private const char BlockOpen = '{';
        private const char BlockClose = '}';
        private const char StatementEnd = ';';

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// コメントと文字列の中身を空白に置き換える(改行は残すので、行番号は元のソースと一致する)。
        /// 以降の解析は、これを通したソースに対して行う。
        /// </summary>
        public static string Strip(string source)
        {
            return CommentsAndStrings.Replace(source, match => NonNewlineCharacter.Replace(match.Value, " "));
        }

        /// <summary>ソースのどこかで、<paramref name="methodName"/> が呼ばれているか。</summary>
        public static bool ContainsCall(string strippedSource, string methodName)
        {
            return Regex.IsMatch(strippedSource, $@"\b{Regex.Escape(methodName)}\s*\(");
        }

        /// <summary>
        /// <paramref name="startMethod"/> の中(から呼ばれる、同じファイルのメソッドの中)で、<paramref name="targetMethod"/> が呼ばれているか。
        /// </summary>
        public static ReachResult CanReach(string strippedSource, string startMethod, string targetMethod)
        {
            List<string> startBodies = FindBodies(strippedSource, startMethod);
            if (startBodies.Count == 0) return ReachResult.MethodNotFound;

            HashSet<string> visited = new() { startMethod };
            Queue<string> pendingBodies = new(startBodies);

            while (pendingBodies.Count > 0)
            {
                string body = pendingBodies.Dequeue();
                foreach (Match call in Call.Matches(body))
                {
                    string name = call.Groups["name"].Value;
                    if (name == targetMethod) return ReachResult.Reached;
                    if (NonMethodWords.Contains(name) || !visited.Add(name)) continue;

                    foreach (string nextBody in FindBodies(strippedSource, name))
                    {
                        pendingBodies.Enqueue(nextBody);
                    }
                }
            }

            return ReachResult.NotReached;
        }

        /// <summary>パターンに一致する箇所の行番号(1始まり)を返す。</summary>
        public static List<int> FindLineNumbers(string strippedSource, Regex pattern)
        {
            List<int> lineNumbers = new();
            foreach (Match match in pattern.Matches(strippedSource))
            {
                lineNumbers.Add(CountLines(strippedSource, match.Index));
            }

            return lineNumbers;
        }

        /// <summary><paramref name="methodName"/> という名前のメソッドの本体(波括弧の中、または=>の右側)を、すべて返す。</summary>
        private static List<string> FindBodies(string strippedSource, string methodName)
        {
            List<string> bodies = new();
            foreach (Match declaration in MethodDeclaration.Matches(strippedSource))
            {
                if (declaration.Groups["name"].Value != methodName) continue;
                if (NonMethodWords.Contains(declaration.Groups["type"].Value)) continue;

                Group open = declaration.Groups["open"];
                int bodyStart = open.Index + open.Length;
                string body = open.Value[0] == BlockOpen
                    ? ReadBlock(strippedSource, bodyStart)
                    : ReadExpression(strippedSource, bodyStart);
                bodies.Add(body);
            }

            return bodies;
        }

        /// <summary>開き波括弧の直後から、対応する閉じ波括弧の直前までを返す。</summary>
        private static string ReadBlock(string source, int startIndex)
        {
            int depth = 1;
            for (int i = startIndex; i < source.Length; i++)
            {
                if (source[i] == BlockOpen)
                {
                    depth++;
                }
                else if (source[i] == BlockClose && --depth == 0)
                {
                    return source.Substring(startIndex, i - startIndex);
                }
            }

            return source.Substring(startIndex);
        }

        /// <summary>式形式のメソッド(=> 式;)の、式の部分を返す。</summary>
        private static string ReadExpression(string source, int startIndex)
        {
            int endIndex = source.IndexOf(StatementEnd, startIndex);
            return endIndex < 0 ? source.Substring(startIndex) : source.Substring(startIndex, endIndex - startIndex);
        }

        private static int CountLines(string source, int index)
        {
            int lineNumber = 1;
            for (int i = 0; i < index; i++)
            {
                if (source[i] == '\n') lineNumber++;
            }

            return lineNumber;
        }
    }
}
