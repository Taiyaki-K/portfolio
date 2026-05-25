using R3;
using RECO.Condition;
using RECO.Core;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VContainer.Unity;

namespace RECO.NPC
{
    public class NPCPlacementCalculator : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly ConditionContext _conditionContext;
        private readonly NPCDataRegistry _dataRegistry;
        private readonly NPCPlacementModel _placementModel;

        private DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public NPCPlacementCalculator(
            ConditionContext conditionContext,
            NPCDataRegistry dataRegistry,
            NPCPlacementModel placementModel)
        {
            _conditionContext = conditionContext;
            _dataRegistry = dataRegistry;
            _placementModel = placementModel;
        }

        void IStartable.Start()
        {
            _conditionContext.OnConditionChanged
            .Subscribe(_ => RecalculateAllLocations())
            .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        /// <summary>
        /// メインメソッド
        /// </summary>
        private void RecalculateAllLocations()
        {
            var processedChars = new HashSet<CharacterType>();
            var occupiedLocations = new HashSet<LocationType>();

            // 1. イベントによる確定配置 (Layer 2)
            ProcessEventScenarios(processedChars, occupiedLocations);

            // 2. 日常スケジュールによる配置 (Layer 3)
            ProcessDailySchedules(processedChars, occupiedLocations);
        }

        /// <summary>
        /// Layer 2: イベントシナリオの処理
        /// </summary>
        private void ProcessEventScenarios(
            HashSet<CharacterType> processedChars, 
            HashSet<LocationType> occupiedLocations)
        {
            foreach (NPCOverrideScenario scenario in _dataRegistry.Events)
            {
                if (!IsEventActive(scenario)) continue;

                // 有効なNPCのみを抽出（PlayerやNoneを除外）
                var validOverrides = scenario.Overrides
                    .Where(e => e.CharacterType != CharacterType.None && e.CharacterType != CharacterType.Player)
                    .ToList();

                // このイベントで使いたい「部屋（Location）」のリストを重複なしで抽出
                var requiredLocations = validOverrides
                    .Select(e => e.PlacementInfo.Location)
                    .Where(loc => loc != LocationType.None)
                    .Distinct();

                // キャラが他で使われていないか & 部屋がすでに取られていないか
                bool canExecuteEvent = true;

                // キャラ被りがあるか？
                foreach (NPCOverrideEntry entry in validOverrides)
                {
                    if (processedChars.Contains(entry.CharacterType))
                    {
                        canExecuteEvent = false;
                        break;
                    }
                }
                // 場所はすでに使用されてないか？
                if (canExecuteEvent)
                {
                    foreach (var loc in requiredLocations)
                    {
                        if (occupiedLocations.Contains(loc))
                        {
                            canExecuteEvent = false;
                            break;
                        }
                    }
                }

                // キャンセル
                if (!canExecuteEvent) continue;

                // 全て空いているなら、全員の配置を確定し、部屋を一括で占有する
                foreach (NPCOverrideEntry entry in validOverrides)
                {
                    _placementModel.SetBasePlacement(entry.CharacterType, entry.PlacementInfo);
                    processedChars.Add(entry.CharacterType);
                }

                foreach (var loc in requiredLocations)
                {
                    occupiedLocations.Add(loc); // 部屋を占有（他のイベントや予定はここを使えなくなる）
                }
            }
        }

        /// <summary>
        /// Layer 3: 日常スケジュール＆ランダム雑談の処理
        /// </summary>
        private void ProcessDailySchedules(
            HashSet<CharacterType> processedChars,
            HashSet<LocationType> occupiedLocations)
        {
            var pendingDefaultPlacements = new List<NPCScheduleData>();

            // --- Step A: 確定配置 (Layer 3) ---
            foreach (NPCScheduleData data in _dataRegistry.Schedules)
            {
                // NPC以外のデータ（PlayerやNone）が誤って登録されている場合はスキップ
                if (data.CharacterType == CharacterType.None || data.CharacterType == CharacterType.Player) continue;

                if (processedChars.Contains(data.CharacterType)) continue;

                bool isConditionMatched = false;

                foreach (var entry in data.Entries)
                {
                    if (IsScheduleMatch(entry)) //ここはFlag、Phaseの条件
                    {
                        var info = entry.PlacementInfo;

                        // 部屋が空いているか？ (Noneなら常にOK)
                        if (info.Location == LocationType.None || !occupiedLocations.Contains(info.Location))
                        {
                            _placementModel.SetBasePlacement(data.CharacterType, info);
                            processedChars.Add(data.CharacterType);

                            if (info.Location != LocationType.None)
                            {
                                occupiedLocations.Add(info.Location); // 部屋を占有
                            }
                            isConditionMatched = true;
                            break; // このキャラの配置完了
                        }
                        // ※条件には合ったが部屋が取られていた場合、次のEntryを見るかDefaultに落ちる
                    }
                }

                if (!isConditionMatched)
                {
                    pendingDefaultPlacements.Add(data);
                }
            }

            // --- Step B: ランダム配置 (Layer 3 Default) ---
            foreach (var data in pendingDefaultPlacements)
            {
                var candidates = data.DefaultPlacementCandidates;

                // ★ 部屋が空いている（またはNoneの）候補だけを抽出
                var available = candidates
                    .Where(info => info.Location == LocationType.None || !occupiedLocations.Contains(info.Location))
                    .ToList();

                if (available.Count > 0)
                {
                    var selected = available[UnityEngine.Random.Range(0, available.Count)];
                    _placementModel.SetBasePlacement(data.CharacterType, selected);

                    if (selected.Location != LocationType.None)
                    {
                        occupiedLocations.Add(selected.Location); // 部屋を占有
                    }
                }
                else
                {
                    // 候補の部屋が全て埋まっていた場合は諦める
                    _placementModel.SetBasePlacement(data.CharacterType, NPCPlacementInfo.None);
                    Debug.LogError($"{data.CharacterType}がスポーンできません！");
                }
            }
        }

        // --- 判定ロジック ---
        private bool IsEventActive(NPCOverrideScenario scenario)
        {
            return scenario.Evaluate(_conditionContext);
        }

        private bool IsScheduleMatch(NPCScheduleEntry entry)
        {
            return entry.Evaluate(_conditionContext);
        }
    }
}
