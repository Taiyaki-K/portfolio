using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RECO.Story
{
    /// <summary>
    /// 単一にする、FlagDatabase
    /// </summary>
    [CreateAssetMenu(fileName = "FlagDatabase", menuName = "RECO/System/FlagDatabase")]
    public class FlagDatabase : ScriptableObject, IFlagDatabase
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        public enum FlagCategory
        {
            None,
            Main,
            Sub,
            System,
            Prologue
        }

        [Serializable]
        public struct FlagEntry
        {
            // ---フィールド---
            [VerticalGroup("フラグ")]
            [HideLabel]
            [SerializeField] private FlagCategory _category;

            [VerticalGroup("フラグ")]
            [HideLabel]
            [SerializeField] private string _flagName;

            [VerticalGroup("メモ")]
            [HideLabel]
            [TextArea(1, 3)] // 複数行入力できるようにする（「表示が」1から3行、入力は無限に可能）
            [SerializeField] private string _description;

            // ---プロパティ---
            [VerticalGroup("フラグ")]
            [ShowInInspector, DisplayAsString, HideLabel]
            [InlineButton("CopyFullKey", "Copy")]
            public string FullKey
            {
                get => $"{_category}/{_flagName}";
                set { /* 何もしない（Odinのグレーアウトを解除するためのダミー） */ }
            }

            // 以下のプロパティは現状ソートのために公開
            public FlagCategory Category => _category;
            public string FlagName => _flagName;

#if UNITY_EDITOR
            // ---メソッド---
            private void CopyFullKey()
            {
                // Unityのクリップボードに文字列を保存
                GUIUtility.systemCopyBuffer = FullKey;
                Debug.Log($"クリップボードにコピーしました: {FullKey}");
            }
#endif
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [Searchable]
        [TableList(
            ShowIndexLabels = true,
            AlwaysExpanded = true,
            ShowPaging = true,
            NumberOfItemsPerPage = 20)]
        [InfoBox("カテゴリ名のフィルタリングは、「System/」のように/まで入れると正しく表示されます")]
        [SerializeField] private List<FlagEntry> _flags = new List<FlagEntry>();

        // 実行時検索の高速化用キャッシュ
        private HashSet<string> _flagCache;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public IReadOnlyList<FlagEntry> Flags => _flags;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public bool Contains(string flagKey)
        {
            if (_flagCache == null)
            {
                _flagCache = new HashSet<string>();
                foreach (var flag in _flags)
                {
                    _flagCache.Add(flag.FullKey);
                }
            }

            return _flagCache.Contains(flagKey);
        }

#if UNITY_EDITOR
        [Title("データ整理", "実際のリストの並び順を整理します")]
        [Button("カテゴリ順にソート", ButtonSizes.Large), GUIColor(0.6f, 1f, 0.6f)]
        private void SortByCategory()
        {
            // Undoに登録（Ctrl+Zで戻せるようにする）
            UnityEditor.Undo.RecordObject(this, "Sort Flags");

            // カテゴリでソートし、同じカテゴリ内では名前順にする
            _flags = _flags.OrderBy(f => f.Category).ThenBy(f => f.FlagName).ToList();

            // 変更を保存対象にする
            UnityEditor.EditorUtility.SetDirty(this);
        }

        [Button("名前順にソート", ButtonSizes.Large), GUIColor(0.6f, 0.8f, 1f)]
        private void SortByName()
        {
            UnityEditor.Undo.RecordObject(this, "Sort Flags");
            _flags = _flags.OrderBy(f => f.FlagName).ToList();
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}