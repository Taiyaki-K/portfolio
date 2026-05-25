using System.Collections.Generic;

using UnityEngine;

using Cysharp.Threading.Tasks;
using R3;

using RECO.Core;

namespace RECO.Menu
{
    public class MenuModel : System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly Stack<MenuType> _menuStack = new(); // Noneは絶対積まない。スタックが空のときはRPにNoneを通知する。
        private readonly ReactiveProperty<MenuType> _currentMenu; // 「今表示すべき画面」を通知するReactiveProperty
        private readonly Subject<Unit> _onBackOutOfAllMenus; // メニューをすべて閉じたときに通知するSubject。Tabによる閉鎖では利用しない
        private DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public ReadOnlyReactiveProperty<MenuType> CurrentMenu => _currentMenu; // GameStateがMenuではないとき、None。
        public Observable<Unit> OnBackOutOfAllMenus => _onBackOutOfAllMenus;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public MenuModel()
        {
            _currentMenu = new ReactiveProperty<MenuType>(MenuType.None)
                .AddTo(ref _bag);
            _onBackOutOfAllMenus = new Subject<Unit>()
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        /// <summary>
        /// GameStateがMenuになったときにTopメニューを開く
        /// </summary>
        public void Open()
        {
            _menuStack.Clear();
            Push(MenuType.Top);
        }

        /// <summary>
        /// システム側からメニューを強制終了する（GameStateの変化を受けて呼ばれる）
        /// ここではイベントを飛ばさない。
        /// </summary>
        public void Close()
        {
            _menuStack.Clear();
            _currentMenu.Value = MenuType.None;
        }

        /// <summary>
        /// メニューを全て閉じ、同時にGameState変更のトリガーとなる完了イベントを鳴らす
        /// </summary>
        public void RequestCloseAll()
        {
            _menuStack.Clear();
            _currentMenu.Value = MenuType.None;
            // これを鳴らすことで、MenuSynchronizerが自動でGameStateを戻す
            _onBackOutOfAllMenus.OnNext(R3.Unit.Default);
        }

        /// <summary>
        /// 新しい画面を上に乗せる
        /// </summary>
        public void Push(MenuType type)
        {
            // 同じ画面防止
            if (_menuStack.Count > 0 && _menuStack.Peek() == type) return;

            _menuStack.Push(type);
            _currentMenu.Value = type;
        }

        /// <summary>
        /// 一つ前の画面に戻る
        /// </summary>
        public void Back()
        {
            if (_menuStack.Count == 0)
            {
                Debug.LogError($"[MenuModel]すでにメニューのスタックは0です");
                return;
            }

            _menuStack.Pop();

            if (_menuStack.Count > 0)
            {
                _currentMenu.Value = _menuStack.Peek();
            }
            else
            {
                _currentMenu.Value = MenuType.None;
                _onBackOutOfAllMenus.OnNext(Unit.Default);
            }
        }
    }
}
