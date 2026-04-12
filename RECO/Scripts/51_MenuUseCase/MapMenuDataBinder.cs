using System;
using System.Collections.Generic;

using R3;
using VContainer;
using VContainer.Unity;

using RECO.Core;
using RECO.NPC;
using RECO.Menu;

namespace RECO.MenuUseCase
{
    /// <summary>
    /// Menuが開かれた際に、NPCPlacementModelからデータを取得してMapMenuDataViewModelにバインドするクラス
    /// </summary>
    public class MapMenuDataBinder : IStartable, IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly NPCPlacementModel _npcModel;
        private readonly MapMenuDataViewModel _viewModel;
        private readonly MenuModel _menuModel; // MenuTypeがMapに切り替わったのを検知するために必要

        private DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public MapMenuDataBinder(
            NPCPlacementModel npcModel,
            MapMenuDataViewModel viewModel,
            MenuModel menuModel)
        {
            _npcModel = npcModel;
            _viewModel = viewModel;
            _menuModel = menuModel;
        }

        void IStartable.Start()
        {
            _menuModel.CurrentMenu
                .Where(menuType => menuType == MenuType.Map)
                .Subscribe(_ => BindData())
                .AddTo(ref _bag);
        }

        void IDisposable.Dispose() => _bag.Dispose();

        private void BindData()
        {
            var newData = new Dictionary<LocationType, List<MapMenuDataViewModel.CharacterMapInfo>>();

            // EnumからすべてのLocationTypeを取得し、全探索して辞書を構築する
            foreach (LocationType loc in Enum.GetValues(typeof(LocationType)))
            {
                if (loc == LocationType.None) continue; // Noneの場合はスキップ

                List<CharacterType> charactersAtLoc = _npcModel.GetCharactersAt(loc);
                if (charactersAtLoc != null && charactersAtLoc.Count > 0)
                {
                    List<MapMenuDataViewModel.CharacterMapInfo> infoList = new();
                    foreach (CharacterType chara in charactersAtLoc)
                    {
                        NPCPlacementType placementType = _npcModel.GetPlacementType(chara);
                        infoList.Add(new MapMenuDataViewModel.CharacterMapInfo(chara, placementType));
                    }
                    newData[loc] = infoList;
                }
            }

            // ViewModelへデータを流し込む（これによってMapMenuPanelの購読処理が走る）
            _viewModel.LocationData.Value = newData;
        }
    }
}
