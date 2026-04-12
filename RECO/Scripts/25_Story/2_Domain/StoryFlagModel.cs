using R3;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RECO.Story
{
    public class StoryFlagModel : IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly IFlagDatabase _flagDatabase;
        private readonly Subject<Unit> _onFlagsChanged;
        private readonly HashSet<string> _activeFlags = new HashSet<string>();
        private DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public Observable<Unit> OnFlagsChanged => _onFlagsChanged;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public StoryFlagModel(IFlagDatabase flagDatabase)
        {
            _flagDatabase = flagDatabase;
            _onFlagsChanged = new Subject<Unit>()
                .AddTo(ref _bag);
        }

        void IDisposable.Dispose() => _bag.Dispose();

        public void SetFlag(string key, bool value)
        {
            if (!_flagDatabase.Contains(key))
            {
                Debug.LogError($"フラグ「{key}」がFlagDatabaseに存在しません");
                return;
            }

            bool changed;
            if (value)
            {
                changed = _activeFlags.Add(key);
            }
            else
            {
                changed = _activeFlags.Remove(key);
            }

            if (changed)
            {
                _onFlagsChanged.OnNext(Unit.Default);
            }
        }

        public bool CheckFlag(string key)
        {
            if (!_flagDatabase.Contains(key))
            {
                Debug.LogError($"フラグ「{key}」がFlagDatabaseに存在しません");
                return false;
            }

            return _activeFlags.Contains(key);
        }

        /// <summary>
        /// 論理演算
        /// </summary>
        /// <param name="required">絶対に必要なフラグ</param>
        /// <param name="forbidden">絶対にあってはならないフラグ</param>
        public bool Evaluate(IReadOnlyList<string> required, IReadOnlyList<string> forbidden)
        {
            if (HasTypoError(required, forbidden))
                return false;

            // 実際の評価処理
            if (required != null)
            {
                foreach (var req in required)
                {
                    if (!_activeFlags.Contains(req))
                    {
                        return false;
                    }
                }
            }

            if (forbidden != null)
            {
                foreach (var forb in forbidden)
                {
                    if (_activeFlags.Contains(forb))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Evaluateのヘルプ関数
        /// </summary>
        private bool HasTypoError(IReadOnlyList<string> required, IReadOnlyList<string> forbidden)
        {
            bool hasTypoError = false;

            if (required != null)
            {
                foreach (var req in required)
                {
                    if (!_flagDatabase.Contains(req))
                    {
                        Debug.LogError($"フラグ「{req}」がFlagDatabaseに存在しません");
                        hasTypoError = true;
                    }
                }
            }

            if (forbidden != null)
            {
                foreach (var forb in forbidden)
                {
                    if (!_flagDatabase.Contains(forb))
                    {
                        Debug.LogError($"フラグ「{forb}」がFlagDatabaseに存在しません");
                        hasTypoError = true;
                    }
                }
            }

            return hasTypoError;
        }
    }
}
