using System.Collections.Generic;
using System.Linq;

using R3;

using RECO.Core;

namespace RECO.NPC
{
    public class NPCPlacementModel : System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        // Layer 2 & 3: 自動計算される本来の居場所
        private readonly Dictionary<CharacterType, ReactiveProperty<NPCPlacementInfo>> _basePlacements = new();
        // Layer 1: Directorなどで強制的に指定された一時的な場所、基本はnullになる
        private readonly Dictionary<CharacterType, ReactiveProperty<NPCPlacementInfo?>> _overridePlacements = new();
        // 外部公開用: 合成された最終的な居場所（ReadOnly）
        private readonly Dictionary<CharacterType, ReadOnlyReactiveProperty<NPCPlacementInfo>> _finalPlacements = new();
        private readonly Observable<(CharacterType NpcId, NPCPlacementInfo Prev, NPCPlacementInfo Current)> _onPlacementChanged;
        private DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public Observable<(CharacterType NpcId, NPCPlacementInfo Prev, NPCPlacementInfo Current)> OnPlacementChanged => _onPlacementChanged;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public NPCPlacementModel(IEnumerable<CharacterType> allCharacters)
        {
            var changedStreams = new List<Observable<(CharacterType, NPCPlacementInfo, NPCPlacementInfo)>>();

            foreach (var type in allCharacters)
            {
                if (type == CharacterType.None || type == CharacterType.Player) continue;

                // 1. Base (Default: None)
                var baseRp = new ReactiveProperty<NPCPlacementInfo>(NPCPlacementInfo.None)
                    .AddTo(ref _bag);
                _basePlacements[type] = baseRp;

                // 2. Override (Default: null)
                var overrideRp = new ReactiveProperty<NPCPlacementInfo?>(null)
                    .AddTo(ref _bag);
                _overridePlacements[type] = overrideRp;

                // 3. Final (CombineLatest)
                // Overrideがあればそれを、なければBaseを採用
                var finalRp = Observable.CombineLatest(
                    baseRp,
                    overrideRp,
                    (b, o) => o ?? b
                ).ToReadOnlyReactiveProperty(NPCPlacementInfo.None)
                .AddTo(ref _bag);
                _finalPlacements[type] = finalRp;

                var charChangeStream = finalRp
                    .Pairwise()
                    .Select(pair => (type, pair.Previous, pair.Current));

                changedStreams.Add(charChangeStream);
            }

            // 全キャラの ReactiveProperty を束ねて、1つの「更新通知イベント」にする
            _onPlacementChanged = Observable.Merge(changedStreams);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        // ==========================================
        // 設定用フィールド
        // ==========================================
        // Layer 2 & 3 (Calculatorによる自動計算用)
        public void SetBasePlacement(CharacterType npcId, NPCPlacementInfo info)
        {
            if (_basePlacements.TryGetValue(npcId, out var rp))
            {
                rp.Value = info;
            }
            else
            {
                UnityEngine.Debug.LogError($"無効なキャラクタータイプです: {npcId}");
            }
        }

        // Layer 1 (Director / Yarnによる一時上書き用)
        public void SetOverridePlacement(CharacterType npcId, NPCPlacementInfo info)
        {
            if (_overridePlacements.TryGetValue(npcId, out var rp))
            {
                rp.Value = info;
            }
            else
            {
                UnityEngine.Debug.LogError($"無効なキャラクタータイプです: {npcId}");
            }
        }

        public void ClearOverridePlacement(CharacterType npcId)
        {
            if (_overridePlacements.TryGetValue(npcId, out var rp))
            {
                rp.Value = null;
            }
            else
            {
                UnityEngine.Debug.LogError($"無効なキャラクタータイプです: {npcId}");
            }
        }

        // ==========================================
        // 取得用メソッド
        // ==========================================
        /// <summary>構造体をそのまま取得</summary>
        public NPCPlacementInfo GetPlacementInfo(CharacterType npcId)
        {
            if (_finalPlacements.TryGetValue(npcId, out var rp))
            {
                return rp.CurrentValue;
            }
            else
            {
                UnityEngine.Debug.LogError($"無効なキャラクタータイプです: {npcId}");
                return NPCPlacementInfo.None;
            }
            
        }

        public LocationType GetLocation(CharacterType npcId) => GetPlacementInfo(npcId).Location;
        public string GetSpotName(CharacterType npcId) => GetPlacementInfo(npcId).SpotName;
        public string GetYarnNode(CharacterType npcId) => GetPlacementInfo(npcId).YarnNode;
        public NPCPlacementType GetPlacementType(CharacterType npcId) => GetPlacementInfo(npcId).PlacementType;

        /// <summary>特定の場所にいるNPCの一覧を取得</summary>
        public List<CharacterType> GetCharactersAt(LocationType location)
        {
            return _finalPlacements
                .Where(kvp => kvp.Value.CurrentValue.Location == location)
                .Select(kvp => kvp.Key)
                .ToList();
        }
    }
}