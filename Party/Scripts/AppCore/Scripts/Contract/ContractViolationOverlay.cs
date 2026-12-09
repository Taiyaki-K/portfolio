#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Text;

using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// 【デバッグ用】<see cref="ContractGuard.Report"/> された違反を、画面上部の赤い帯で知らせる。
    /// EditorとDevelopment Buildでのみ有効で、最初の報告があったときに自動で生成される(シーンへの配置は不要)。
    /// 帯は一定時間(<c>MessageLifetimeSeconds</c>)で消える。クリックすると今出ている分をすべて消せる。ゲームの進行は止めない。
    /// </summary>
    public sealed class ContractViolationOverlay : MonoBehaviour
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>帯に出している1件の違反。同じ文面が繰り返し報告されたら、行を増やさず回数だけ増やす。</summary>
        private sealed class Entry
        {
            public string Message;
            public int Count;
            public float ExpireTime;
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string Header = "ルール違反を検出しました(クリックで消す)";
        private const int FontSize = 22;
        private const float ReferenceScreenHeight = 1080f;
        private const float BannerPadding = 12f;
        private const float MessageLifetimeSeconds = 30f;
        private const int MaxEntries = 5;
        private static readonly Color BannerColor = new(0.75f, 0.05f, 0.05f, 0.92f);

        private static ContractViolationOverlay _instance;

        private readonly List<Entry> _entries = new();
        private readonly StringBuilder _builder = new();

        private GUIStyle _labelStyle;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>違反を帯に追加する。必要ならオーバーレイを生成する。<see cref="ContractGuard"/> からだけ呼ばれる。</summary>
        internal static void Show(string message)
        {
            if (_instance == null)
            {
                GameObject host = new(nameof(ContractViolationOverlay));
                DontDestroyOnLoad(host);
                _instance = host.AddComponent<ContractViolationOverlay>();
            }

            _instance.AddEntry(message);
        }

        private void AddEntry(string message)
        {
            float expireTime = Time.unscaledTime + MessageLifetimeSeconds;

            foreach (Entry existing in _entries)
            {
                if (existing.Message != message) continue;

                existing.Count++;
                existing.ExpireTime = expireTime;
                return;
            }

            _entries.Add(new Entry { Message = message, Count = 1, ExpireTime = expireTime });
            if (_entries.Count > MaxEntries)
            {
                _entries.RemoveAt(0);
            }
        }

        private void Update()
        {
            _entries.RemoveAll(entry => entry.ExpireTime <= Time.unscaledTime);
        }

        private void OnGUI()
        {
            if (_entries.Count == 0) return;

            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = FontSize, wordWrap = true };
                _labelStyle.normal.textColor = Color.white;
            }

            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;

            float scale = Screen.height / ReferenceScreenHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            string text = BuildText();
            float bannerWidth = Screen.width / scale;
            float textWidth = bannerWidth - BannerPadding * 2f;
            float textHeight = _labelStyle.CalcHeight(new GUIContent(text), textWidth);
            Rect bannerRect = new(0f, 0f, bannerWidth, textHeight + BannerPadding * 2f);
            Rect textRect = new(BannerPadding, BannerPadding, textWidth, textHeight);

            GUI.color = BannerColor;
            GUI.DrawTexture(bannerRect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(textRect, text, _labelStyle);

            Event current = Event.current;
            bool isClicked = current.type == EventType.MouseDown && bannerRect.Contains(current.mousePosition);
            if (isClicked)
            {
                current.Use();
            }

            GUI.color = previousColor;
            GUI.matrix = previousMatrix;

            if (isClicked)
            {
                _entries.Clear();
            }
        }

        private string BuildText()
        {
            _builder.Clear();
            _builder.AppendLine(Header);

            foreach (Entry entry in _entries)
            {
                _builder.Append("・").Append(entry.Message);
                if (entry.Count > 1)
                {
                    _builder.Append(" (x").Append(entry.Count).Append(')');
                }

                _builder.AppendLine();
            }

            return _builder.ToString();
        }
    }
}
#endif
