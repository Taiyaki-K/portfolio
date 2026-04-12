using R3;
using RECO.Core;
using RECO.Location;
using RECO.NPC;
using System.Collections.Generic;
using UnityEngine;
using VContainer.Unity;
using Yarn.Unity;

namespace RECO.NPC
{
    public class NPCSpawnPresenter : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly LocationModel _playerLocationModel;
        private readonly NPCPlacementModel _placementModel;
        private readonly INPCSpawner _spawner;
        private DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public NPCSpawnPresenter(
            LocationModel playerLocationModel,
            NPCPlacementModel placementModel,
            INPCSpawner spawner)
        {
            _playerLocationModel = playerLocationModel;
            _placementModel = placementModel;
            _spawner = spawner;
        }

        void IStartable.Start()
        {
            // プレイヤーの移動
            _playerLocationModel.CurrentLocation
                .Where(loc => loc != LocationType.None)
                .Subscribe(loc => RefreshRoom(loc))
                .AddTo(ref _bag);

            // NPC配置の変更
            _placementModel.OnPlacementChanged
                .Where(change => change.Current.Location != LocationType.None)
                .Subscribe(change => HandleNpcPlacementChanged(change.NpcId, change.Prev, change.Current)) // タプルを分解して渡す
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose()
        {
            _spawner.ClearAll();
            _bag.Dispose();
        }

        private void RefreshRoom(LocationType currentLocation)
        {
            // 1. 全部消す
            _spawner.ClearAll();

            // 2. データからリストを取得
            var charactersInRoom = _placementModel.GetCharactersAt(currentLocation);

            // 3. 生成命令を出すだけ
            foreach (var charType in charactersInRoom)
            {
                var spotName = _placementModel.GetSpotName(charType);

                Debug.Log($"{charType}{currentLocation}{spotName}");

                _spawner.Spawn(charType, currentLocation, spotName);
            }
        }

        /// <summary>
        /// 個別のNPCの配置変更ハンドラ（イベント等による部分的な更新）
        /// </summary>
        private void HandleNpcPlacementChanged(CharacterType npcId, NPCPlacementInfo prev, NPCPlacementInfo current)
        {
            var playerLoc = _playerLocationModel.CurrentLocation.CurrentValue;
            var prevLoc = prev.Location;
            var currLoc = current.Location;

            // プレイヤーの場所が未確定(None)の時は、個別の入退室処理を行わない
            if (playerLoc == LocationType.None) return;

            // プレイヤーがいない部屋同士での移動なら無視
            if (prevLoc != playerLoc && currLoc != playerLoc) return;

            // パターンA: プレイヤーのいる部屋から別の部屋へ移動した（退室）
            if (prevLoc == playerLoc && currLoc != playerLoc)
            {
                _spawner.Despawn(npcId);
            }
            // パターンB: 別の部屋からプレイヤーのいる部屋へ来た（入室）
            else if (prevLoc != playerLoc && currLoc == playerLoc)
            {
                _spawner.Spawn(npcId, currLoc, current.SpotName);
            }

            //// パターンC: プレイヤーのいる部屋の中で、立ち位置（Spot）が変わった
            //else if (prevLoc == playerLoc && currLoc == playerLoc)
            //{
            //    if (prev.SpotName != current.SpotName)
            //    {
            //        // 一旦消して、新しい場所に出し直す
            //        // （※将来的に「歩いて移動させる」アニメーション等を入れる場合はここを拡張します）
            //        _spawner.Despawn(npcId);
            //        _spawner.Spawn(npcId, currLoc, current.SpotName);
            //    }
            //}
            //↑これは必要なさそう
        }
    }
}