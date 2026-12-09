using System;
using System.Collections.Generic;
using System.Threading;

using UnityEngine;

using Cysharp.Threading.Tasks;
using KanKikuchi.AudioManager;
using R3;

namespace Party.AppCore
{
    /// <summary>
    /// ゲーム全体フロー(Overview → ミニゲーム本編 → Result → … → FinalResult)を統括する常駐Singleton。
    /// ミニゲームの抽選、プレイヤー別の累計勝利数の管理、共有シーンへの遷移、セッション終了判定を担う。
    /// Bootstrapシーンに <see cref="PlayerAgentRepository"/> と並べて配置し、以降のシーン遷移でも破棄されない。
    /// Bootstrapシーンは常にBuild Settingsの最初のシーンであり、<see cref="BootstrapEntryPoint"/> が
    /// 通常はTitleへ、テストランチャー使用時は指定されたミニゲームへ遷移させる。
    /// Overview/Resultなどの各パネルは、このクラスを <see cref="Instance"/> 経由で呼ぶ。
    /// シーン遷移はすべてこのクラスを通り、幕(<see cref="SceneTransitionCurtain"/>。起動時にこのクラスが作る)で隠して読み込む。
    /// 読み込みが終わるたびに(幕の裏で)、そのシーン用のBGMへ切り替える。
    /// </summary>
    public sealed class GameSession : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        internal const int MinWinThreshold = 1;
        internal const int MaxWinThreshold = 99; // Result/FinalResultの勝利数の表示は、2桁までを想定している。
        private const int DefaultWinThreshold = 3;
        private const float DefaultFinishBgmFadeSeconds = 0.3f;
        private const string UnknownGameName = "(不明なミニゲーム)";

        private static GameSession _instance;

        [Header("ミニゲーム")]
        [SerializeField] private MiniGameDefinition[] _miniGameDefinitions;
        [SerializeReference] private IMiniGameSelector _miniGameSelector;

        [Header("ルール")]
        [SerializeField] private int _winThreshold = DefaultWinThreshold;

        [Header("共有シーン名")]
        [SerializeField] private string _overviewSceneName;
        [SerializeField] private string _resultSceneName;
        [SerializeField] private string _finalResultSceneName;
        [SerializeField] private string _titleSceneName;

        [Header("共有シーンのBGM(空ならBGMを止める。今鳴っている曲と同じなら鳴らし直さず続ける)")]
        [SerializeField, Tooltip("Title(Lobby)のBGM。「PRESS ANY BUTTON」の画面では流さず、人数選択へ進んでから流れる。")]
        private AudioClip _titleBgm;
        [SerializeField] private AudioClip _overviewBgm;
        [SerializeField] private AudioClip _resultBgm;
        [SerializeField] private AudioClip _finalResultBgm;
        [SerializeField, Tooltip("ミニゲーム本編のBGM。MiniGameDefinition側のBGMが空のときに使う。")]
        private AudioClip _defaultMiniGameBgm;
        [SerializeField, Min(0f), Tooltip("ミニゲームが決着した瞬間(FINISH!)に、BGMをフェードアウトで止める秒数。0なら即停止。FINISH!の効果音(着弾の瞬間)に重ならない短さにする。")]
        private float _finishBgmFadeSeconds = DefaultFinishBgmFadeSeconds;

        [Header("シーン遷移の幕(黄色い帯の斜めワイプ)")]
        [SerializeField, Tooltip("幕が閉じる・開く秒数と色。再生中に変えた場合は、次の遷移から反映される。")]
        private SceneTransitionCurtain.Settings _curtainSettings = new();

        private readonly List<MiniGameDefinition> _history = new();
        private int[] _winCounts = Array.Empty<int>();
        private int _playerCount;
        private bool _isSessionActive;
        private MiniGameDefinition _currentMiniGame;
        private GameResult _lastResult;
        private SceneTransitionCurtain _curtain;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public static GameSession Instance => _instance;

        /// <summary>現在のOverview対象/プレイ対象のミニゲーム。</summary>
        public MiniGameDefinition CurrentMiniGame => _currentMiniGame;

        /// <summary>直近のミニゲームの着順結果。まだ1回もプレイしていなければnull。</summary>
        public GameResult LastResult => _lastResult;

        /// <summary>参加人数。</summary>
        public int PlayerCount => _playerCount;

        /// <summary>
        /// セッション進行中(セッション開始〜タイトルへの復帰完了まで)かどうか。
        /// この間は参加プレイヤー全員のコントローラーが接続されている必要があり、切断されると
        /// <see cref="ControllerDisconnectHandler"/> がゲームを一時停止する。
        /// </summary>
        public bool IsSessionActive => _isSessionActive;

        /// <summary>勝利数の閾値。この数に到達したプレイヤーが出た時点でセッション終了。</summary>
        public int WinThreshold => _winThreshold;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            // 幕は新しいスクリプトなのでシーンには置かず、ここで子として作る(このオブジェクトと一緒にシーンをまたいで残る)。
            _curtain = SceneTransitionCurtain.Create(transform, _curtainSettings);
        }

        /// <summary>
        /// 指定した参加人数で新しいセッションを開始する。勝利数と履歴をリセットし、最初のOverviewへ遷移する。
        /// </summary>
        public async UniTask StartSessionAsync(int playerCount, CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);

            ResetSessionState(playerCount);

            SelectNextMiniGame(); // _currentMiniGame が更新される
            await LoadSceneAsync(_overviewSceneName, _overviewBgm, linkedCts.Token); // 更新された情報をもってOverviewへ
        }

        /// <summary>
        /// Overview画面から本編へ進む。<see cref="CurrentMiniGame"/> のシーンを読み込む。
        /// </summary>
        public async UniTask AdvanceToMiniGameAsync(CancellationToken ct = default)
        {
            if (_currentMiniGame == null)
            {
                Debug.LogError("[GameSession] CurrentMiniGameが未設定です。StartSessionAsync より前に呼ばれた可能性があります。");
                return;
            }

            await LoadMiniGameAndSubscribeAsync(_currentMiniGame, ct);
        }

        /// <summary>
        /// テストランチャー専用: Lobbyを経由せず、指定したミニゲームのOverview画面から直接テストを始める。
        /// <see cref="BootstrapEntryPoint"/> からのみ呼ばれる想定。
        /// </summary>
        internal async UniTask EnterStandaloneOverviewTestAsync(
            MiniGameDefinition miniGame, int playerCount, CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);

            ResetSessionState(playerCount);
            _currentMiniGame = miniGame;
            await LoadSceneAsync(_overviewSceneName, _overviewBgm, linkedCts.Token);
        }

        /// <summary>
        /// テストランチャー専用: Lobby・Overviewを経由せず、指定したミニゲームの本編シーンへ直接入る。
        /// <see cref="BootstrapEntryPoint"/> からのみ呼ばれる想定。
        /// </summary>
        internal async UniTask EnterStandaloneMiniGameTestAsync(
            MiniGameDefinition miniGame, int playerCount, CancellationToken ct = default)
        {
            ResetSessionState(playerCount);
            await LoadMiniGameAndSubscribeAsync(miniGame, ct);
        }

        /// <summary>
        /// デバッグメニュー(<see cref="DebugMenuOverlay"/>)用: 勝利数の閾値を変える。値は <see cref="MinWinThreshold"/>〜<see cref="MaxWinThreshold"/> に丸める。
        /// セッション中は何もしない(進行中のゲームのルールは変えない)。
        /// </summary>
        internal void SetWinThreshold(int winThreshold)
        {
            if (_isSessionActive) return;

            _winThreshold = Mathf.Clamp(winThreshold, MinWinThreshold, MaxWinThreshold);
        }

        private void ResetSessionState(int playerCount)
        {
            _playerCount = playerCount;
            _isSessionActive = true;
            _winCounts = new int[playerCount];
            _history.Clear();
            _lastResult = null;
        }

        /// <summary>
        /// 指定したミニゲームのシーンを読み込み、その決着(<see cref="MiniGameBase.OnFinished"/>)を購読する。
        /// 購読は、読み込みの直後(幕が開く前)に行う。
        /// 本編のBGMは、読み込み直後は止めておき、カウントダウンが終わった(<see cref="MiniGameBase.CountdownRemaining"/> が0になった)
        /// 瞬間から流す(カウントダウンのSEを聞き取りやすくするため)。
        /// 依存方向は GameSession → MiniGameBase の一方向。
        /// </summary>
        private async UniTask LoadMiniGameAndSubscribeAsync(MiniGameDefinition miniGame, CancellationToken ct)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);

            _currentMiniGame = miniGame;
            await LoadSceneAsync(
                miniGame.SceneName, null, () => SubscribeLoadedMiniGame(miniGame), interruptsTransition: false, linkedCts.Token);
        }

        /// <summary>読み込んだ本編シーンの <see cref="MiniGameBase"/> を探して、BGMの開始・停止と決着を購読する。</summary>
        private void SubscribeLoadedMiniGame(MiniGameDefinition miniGame)
        {
            AudioClip miniGameBgm = miniGame.Bgm != null ? miniGame.Bgm : _defaultMiniGameBgm;
            MiniGameBase miniGameInstance = FindAnyObjectByType<MiniGameBase>();
            if (miniGameInstance == null)
            {
                Debug.LogError($"[GameSession] シーン '{miniGame.SceneName}' に MiniGameBase が見つかりません。");
                SwitchBgm(miniGameBgm);
                return;
            }

            miniGameInstance.CountdownRemaining
                .Where(remaining => remaining <= 0)
                .Take(1)
                .Subscribe(_ => SwitchBgm(miniGameBgm))
                .AddTo(miniGameInstance);

            miniGameInstance.OnFinishing
                .Subscribe(_ => FadeOutBgm(_finishBgmFadeSeconds))
                .AddTo(miniGameInstance);

            miniGameInstance.OnFinished
                .Subscribe(ReportResult)
                .AddTo(miniGameInstance);
        }

        /// <summary>
        /// ミニゲーム本編の着順結果を受け取る(<see cref="MiniGameBase.OnFinished"/> の購読ハンドラ)。
        /// 勝利数を加算し、Result画面へ遷移する。
        /// 結果が null(ミニゲームが結果を作れなかった。MiniGameBase が報告済み)なら、展示を止めないよう、参加者全員の同着として進める。
        /// </summary>
        private void ReportResult(GameResult result)
        {
            result ??= GameResult.AllTied(_playerCount);

            _lastResult = result;
            if (_currentMiniGame != null) _history.Add(_currentMiniGame);

            ReportResultProblems(result);

            foreach (int winnerIndex in result.Winners)
            {
                // 範囲外のIndexは ReportResultProblems で報告済みなので、ここでは黙って無視する。
                if (winnerIndex < 0 || winnerIndex >= _winCounts.Length) continue;

                _winCounts[winnerIndex]++;
            }

            MoveToResultAsync().Forget();
        }

        /// <summary>
        /// ミニゲームが渡した着順が参加人数と食い違っていないかを検査し、おかしければ <see cref="ContractGuard"/> へ報告する(処理は止めない)。
        /// 正しい形は、プレイヤー番号 0〜人数-1 の全員が、1回ずつ含まれていること。
        /// </summary>
        private void ReportResultProblems(GameResult result)
        {
            int playerCount = _winCounts.Length;
            if (playerCount == 0) return;

            List<string> problems = new();
            bool[] isRanked = new bool[playerCount];

            foreach (IReadOnlyList<int> tier in result.Tiers)
            {
                foreach (int playerIndex in tier)
                {
                    if (playerIndex < 0 || playerIndex >= playerCount)
                    {
                        problems.Add($"範囲外のプレイヤー番号 {playerIndex} が含まれている");
                    }
                    else if (isRanked[playerIndex])
                    {
                        problems.Add($"プレイヤー番号 {playerIndex} が重複している");
                    }
                    else
                    {
                        isRanked[playerIndex] = true;
                    }
                }
            }

            for (int playerIndex = 0; playerIndex < playerCount; playerIndex++)
            {
                if (!isRanked[playerIndex])
                {
                    problems.Add($"プレイヤー番号 {playerIndex} が含まれていない");
                }
            }

            if (problems.Count == 0) return;

            string gameName = _currentMiniGame != null ? _currentMiniGame.GameName : UnknownGameName;
            ContractGuard.Report(
                $"[{gameName}] FinishGame() に渡した GameResult が参加人数({playerCount}人)と合っていません: {string.Join("、", problems)}。"
                + $"プレイヤー番号 0〜{playerCount - 1} の全員を、1回ずつ含めてください。", _currentMiniGame);
        }

        /// <summary>
        /// Result画面から次へ進む。セッション終了なら FinalResult、そうでなければ次のミニゲームのOverviewへ。
        /// </summary>
        public async UniTask ProceedFromResultAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);

            if (IsSessionFinished())
            {
                await LoadSceneAsync(_finalResultSceneName, _finalResultBgm, linkedCts.Token);
                return;
            }

            SelectNextMiniGame();
            await LoadSceneAsync(_overviewSceneName, _overviewBgm, linkedCts.Token);
        }

        /// <summary>
        /// タイトル画面へ入る。起動直後(<see cref="BootstrapEntryPoint"/>)、FinalResultからの復帰、
        /// Escでの強制復帰(<see cref="EmergencyResetController"/>)のすべてがここを通る。
        /// 別のシーン遷移の途中に呼ばれても、その遷移を打ち切ってタイトルへ向かう(Escで必ず戻れるように)。
        /// セッション状態は次の <see cref="StartSessionAsync"/> でリセットされる。
        /// <see cref="IsSessionActive"/> はタイトルの読み込みが完了してから(幕が開く前に)false になる
        /// (切断による一時停止中にEscで戻る場合、読み込み中に元のゲームが動き出さないようにするため)。
        /// Titleに入った時点ではBGMを止める(最初の「PRESS ANY BUTTON」の画面は無音)。
        /// BGMは、Lobby側が人数選択へ進んだときに <see cref="SetTitleBgmActive"/> で流し始める。
        /// </summary>
        public async UniTask ReturnToTitleAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            await LoadSceneAsync(_titleSceneName, null, EndSession, interruptsTransition: true, linkedCts.Token);
        }

        private void EndSession()
        {
            _isSessionActive = false;
        }

        /// <summary>
        /// Title(Lobby)のBGMを流す/止める。Lobbyが、「PRESS ANY BUTTON」の画面では止め、人数選択以降では流すために呼ぶ。
        /// 既に同じ曲が鳴っていれば鳴らし直さず続ける。
        /// </summary>
        public void SetTitleBgmActive(bool isActive)
        {
            SwitchBgm(isActive ? _titleBgm : null);
        }

        /// <summary>
        /// いずれかのプレイヤーが勝利数の閾値に到達したか(= セッション終了か)を返す。
        /// </summary>
        public bool IsSessionFinished()
        {
            for (int i = 0; i < _winCounts.Length; i++)
            {
                if (_winCounts[i] >= _winThreshold) return true;
            }

            return false;
        }

        /// <summary>
        /// 最終的な優勝者のプレイヤーIndex一覧を返す。最多勝利数が並んだ場合は同率優勝として全員を返す。
        /// </summary>
        public IReadOnlyList<int> GetFinalWinners()
        {
            int maxWins = 0;
            for (int i = 0; i < _winCounts.Length; i++)
            {
                if (_winCounts[i] > maxWins) maxWins = _winCounts[i];
            }

            List<int> winners = new(_winCounts.Length);
            for (int i = 0; i < _winCounts.Length; i++)
            {
                if (_winCounts[i] == maxWins) winners.Add(i);
            }

            return winners;
        }

        /// <summary>指定プレイヤーの現在の累計勝利数を返す。範囲外なら0。</summary>
        public int GetWinCount(int playerIndex)
        {
            if (playerIndex < 0 || playerIndex >= _winCounts.Length) return 0;
            return _winCounts[playerIndex];
        }

        private async UniTaskVoid MoveToResultAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            await LoadSceneAsync(_resultSceneName, _resultBgm, linkedCts.Token);
        }

        /// <summary>
        /// 次のミニゲームを選択する。_currentMiniGameが更新されるのみ。
        /// </summary>
        private void SelectNextMiniGame()
        {
            List<MiniGameDefinition> candidates = new(_miniGameDefinitions.Length);
            foreach (MiniGameDefinition definition in _miniGameDefinitions)
            {
                if (definition != null && definition.SupportsPlayerCount(_playerCount))
                {
                    candidates.Add(definition);
                }
            }

            if (candidates.Count == 0)
            {
                Debug.LogError($"[GameSession] {_playerCount}人でプレイ可能なミニゲームが1つもありません。");
                _currentMiniGame = null;
                return;
            }

            if (_miniGameSelector == null)
            {
                Debug.LogError("[GameSession] MiniGameSelector が未設定です。Inspectorで実装を割り当ててください。");
                _currentMiniGame = candidates[0];
                return;
            }

            _currentMiniGame = _miniGameSelector.SelectNext(candidates, _history);
        }

        /// <summary>共有シーンへの遷移。読み込み後の処理が無く、途中の遷移も打ち切らない(<see cref="LoadSceneAsync(string, AudioClip, Action, bool, CancellationToken)"/> を参照)。</summary>
        private UniTask LoadSceneAsync(string sceneName, AudioClip bgm, CancellationToken ct = default)
        {
            return LoadSceneAsync(sceneName, bgm, null, false, ct);
        }

        /// <summary>
        /// シーンを幕(<see cref="SceneTransitionCurtain"/>)で隠して読み込む。幕を閉じる → 読み込む → そのシーン用のBGMへ切り替えて
        /// <paramref name="onLoaded"/> を呼ぶ → 幕を開く、の順に進み、幕が開き切ったら終わる(読み込み中は前のBGMが鳴り続ける)。
        /// 別の遷移の途中に呼ばれた場合、<paramref name="interruptsTransition"/> が true(タイトルへ戻る)なら、途中の遷移を打ち切って引き継ぐ。
        /// false なら遷移せずに <see cref="OperationCanceledException"/> で抜ける。幕が閉じる間も前の画面は動いているので、
        /// その画面から届いた遷移の要求(Escを押した直後に本編が決着した、など)で、Escでのタイトル復帰が上書きされないようにするため。
        /// </summary>
        private async UniTask LoadSceneAsync(
            string sceneName, AudioClip bgm, Action onLoaded, bool interruptsTransition, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError("[GameSession] 遷移先シーン名が空です。Inspectorの共有シーン名設定を確認してください。");
                return;
            }

            if (_curtain.IsTransitioning && !interruptsTransition)
            {
                Debug.Log($"[GameSession] 別のシーン遷移の途中なので、'{sceneName}' への遷移は行いません。");
                throw new OperationCanceledException();
            }

            await _curtain.PlayAsync(async transitionToken =>
            {
                await SceneLoader.LoadAsync(sceneName).ToUniTask(cancellationToken: transitionToken);
                SwitchBgm(bgm);
                onLoaded?.Invoke();
            }, ct);
        }

        /// <summary>BGMをフェードアウトで止める。0秒以下なら即停止。</summary>
        private static void FadeOutBgm(float fadeSeconds)
        {
            BGMManager bgmManager = BGMManager.Instance;
            if (fadeSeconds <= 0f)
            {
                bgmManager.Stop();
                return;
            }

            bgmManager.FadeOut(fadeSeconds);
        }

        /// <summary>
        /// BGMを切り替える。空なら止める。今鳴っている曲と同じなら鳴らし直さず続ける
        /// (曲の同一判定はライブラリの仕様で <see cref="AudioClip.name"/> で行うため、BGMの名前は重複させないこと)。
        /// </summary>
        private static void SwitchBgm(AudioClip bgm)
        {
            BGMManager bgmManager = BGMManager.Instance;
            if (bgm == null)
            {
                bgmManager.Stop();
                return;
            }

            if (bgmManager.GetCurrentAudioNames().Contains(bgm.name)) return;

            bgmManager.Play(bgm);
        }
    }
}
