using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

using KanKikuchi.AudioManager;

namespace Party.AppCore
{
    /// <summary>
    /// ミニゲームを検査するEditor専用の仕組み。1つの <see cref="MiniGameDefinition"/> について、定義アセット・本編シーン・スクリプトから
    /// 必要な事実(<see cref="GameFacts"/>)を集め、<see cref="MiniGameCheckRules.All"/> の全項目を順に判定して結果を返す。
    /// シーンはまだ開かれていなければ一時的に追加で開き、事実を取り出したらすぐ閉じる(今開いているシーンは触らない。開いていれば保存前の変更も含めて検査する)。
    /// 呼び出し側は検査ウィンドウ(<see cref="MiniGameValidatorWindow"/>)だけ。
    /// </summary>
    internal static class MiniGameValidator
    {
        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>プロジェクト内のすべての <see cref="MiniGameDefinition"/> を返す。</summary>
        public static IEnumerable<MiniGameDefinition> FindAllDefinitions()
        {
            return AssetDatabase.FindAssets($"t:{nameof(MiniGameDefinition)}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<MiniGameDefinition>)
                .Where(definition => definition != null);
        }

        /// <summary>プロジェクト内のすべてのミニゲームを検査する。Playモード中は呼べない。</summary>
        public static List<GameCheckResult> ValidateAll()
        {
            return FindAllDefinitions().Select(Validate).ToList();
        }

        /// <summary>指定したミニゲームを、全項目について検査する。Playモード中は呼べない。</summary>
        public static GameCheckResult Validate(MiniGameDefinition definition)
        {
            GameFacts facts = CollectFacts(definition);

            List<RuleResult> results = new(MiniGameCheckRules.All.Count);
            foreach (CheckRule rule in MiniGameCheckRules.All)
            {
                results.Add(new RuleResult(rule, Evaluate(rule, facts)));
            }

            return new GameCheckResult(definition, results);
        }

        /// <summary>1項目を判定する。判定の処理自体が例外を出したら、検査できなかったことを問題として返す(他の項目の検査は続ける)。</summary>
        private static CheckOutcome Evaluate(CheckRule rule, GameFacts facts)
        {
            // 実行時判定の項目はここでは判定しない(ウィンドウは IsRuntimeOnly を見て表示を切り替える)。
            if (rule.IsRuntimeOnly) return CheckOutcome.Skip(string.Empty);

            try
            {
                return rule.Evaluate(facts);
            }
            catch (Exception exception)
            {
                return CheckOutcome.Fail($"この項目を検査している途中でエラーが起きました: {exception.Message}", facts.Definition);
            }
        }

        // ---------- 事実の収集 ----------
        private static GameFacts CollectFacts(MiniGameDefinition definition)
        {
            GameFacts facts = new() { Definition = definition };
            if (string.IsNullOrWhiteSpace(definition.SceneName)) return facts;

            facts.ScenePaths = FindScenePaths(definition.SceneName);
            if (facts.ScenePaths.Length == 0) return facts;

            facts.SceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(facts.ScenePaths[0]);
            InspectScene(facts);
            return facts;
        }

        /// <summary>
        /// ファイル名(拡張子なし)が <paramref name="sceneName"/> と完全に一致するシーンのパスを探す。
        /// 探し方はEditor再生時の <c>SceneLoader</c> と同じ(Build Settingsには依存しない)。internalなので共有せず同じ処理を持つ。
        /// </summary>
        private static string[] FindScenePaths(string sceneName)
        {
            return AssetDatabase.FindAssets($"t:Scene {sceneName}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => Path.GetFileNameWithoutExtension(path) == sceneName)
                .ToArray();
        }

        /// <summary>
        /// 本編シーンを開いて(開いていなければ一時的に追加で開いて)、BGMAssistant の有無、MiniGameBase 継承スクリプトの数、
        /// 1つだけのときはその型・制限時間の設定・スクリプトのアセットを <paramref name="facts"/> に取り出す。
        /// </summary>
        private static void InspectScene(GameFacts facts)
        {
            string scenePath = facts.ScenePaths[0];
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            bool wasAlreadyLoaded = scene.IsValid() && scene.isLoaded;

            try
            {
                if (!wasAlreadyLoaded)
                {
                    scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                }

                GameObject[] roots = scene.GetRootGameObjects();

                facts.BgmAssistantObjectNames = roots
                    .SelectMany(root => root.GetComponentsInChildren<BGMAssistant>(true))
                    .Select(assistant => assistant.gameObject.name)
                    .ToArray();

                MiniGameBase[] games = roots
                    .SelectMany(root => root.GetComponentsInChildren<MiniGameBase>(true))
                    .ToArray();

                facts.GameCount = games.Length;
                if (games.Length != 1) return;

                facts.GameType = games[0].GetType();
                facts.HasTimeLimit = games[0].HasTimeLimit;
                facts.GameScript = MonoScript.FromMonoBehaviour(games[0]);
                facts.GameScriptPath = facts.GameScript != null ? AssetDatabase.GetAssetPath(facts.GameScript) : string.Empty;
            }
            catch (Exception exception)
            {
                facts.SceneOpenError = exception.Message;
            }
            finally
            {
                if (!wasAlreadyLoaded && scene.IsValid())
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }
}
