using System;
using System.Reflection;
using System.Threading;

using UnityEngine;

using Cysharp.Threading.Tasks;
using R3;

namespace Party.AppCore
{
    /// <summary>
    /// すべてのミニゲーム本編シーンのルートに1つ配置する基底クラス。
    /// シーン開始時のカウントダウン演出、任意の制限時間タイマー、着順結果の受付を共通処理として提供する。
    /// ミニゲーム制作者はこのクラスを継承し、必要なら <see cref="OnSceneReady"/> でカウントダウン前の準備を行い、
    /// <see cref="OnCountdownFinished"/> でゲームを開始し、決着がついたら <see cref="FinishGame"/> に
    /// <see cref="GameResult"/> を渡すだけでよい。
    /// <see cref="FinishGame"/> が呼ばれると、まず <see cref="OnFinishing"/>(「FINISH!」演出の開始合図)が流れ、
    /// <c>_finishPresentationSeconds</c> 秒だけ待ってから <see cref="OnFinished"/> が流れて、結果がゲーム全体フロー(GameSession)へ伝わる。
    /// 「FINISH!」の演出中にも点数が変わるゲームは、引数なしの <see cref="FinishGame()"/> で決着だけを知らせ、
    /// 結果はリザルト画面へ進む直前に <see cref="CreateFinalResult"/> で作ればよい。
    /// </summary>
    public abstract class MiniGameBase : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const int DefaultCountdownSeconds = 3;
        private const float DefaultTimeLimitSeconds = 60f;
        private const int CountdownTickIntervalSeconds = 1;
        private const float DefaultFinishPresentationSeconds = 2f;
        private const BindingFlags OverrideLookupFlags = BindingFlags.Instance | BindingFlags.NonPublic;

        [SerializeField] private int _countdownSeconds = DefaultCountdownSeconds;
        [SerializeField] private bool _useTimeLimit;
        [SerializeField] private float _timeLimitSeconds = DefaultTimeLimitSeconds;
        [SerializeField, Tooltip("決着がついてからリザルト画面へ進むまでの待ち時間(秒)。FinishPanelの「FINISH!」演出を見せる時間。")]
        private float _finishPresentationSeconds = DefaultFinishPresentationSeconds;

        private ReactiveProperty<int> _countdownRemaining;
        private ReactiveProperty<float> _timeRemaining;
        private Subject<Unit> _onFinishing;
        private Subject<GameResult> _onFinished;
        private bool _isRunning;
        private bool _isFinished;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>カウントダウンの残り秒数。<c>3 → 2 → 1 → 0</c> と変化し、0になった時点で本編開始。</summary>
        public ReadOnlyReactiveProperty<int> CountdownRemaining => _countdownRemaining;

        /// <summary>制限時間の残り秒数。<see cref="HasTimeLimit"/> がfalseのときは常に0。</summary>
        public ReadOnlyReactiveProperty<float> TimeRemaining => _timeRemaining;

        /// <summary>
        /// 決着がついた瞬間(<see cref="FinishGame"/> が呼ばれた瞬間)に一度だけ通知する。「FINISH!」演出の開始合図。
        /// リザルト画面へ進むのは、この後 <c>_finishPresentationSeconds</c> 秒待ってから流れる <see cref="OnFinished"/>。
        /// </summary>
        public Observable<Unit> OnFinishing => _onFinishing;

        /// <summary>
        /// 「FINISH!」演出を見せ終えて、着順をゲーム全体フロー(GameSession)へ渡す合図。一度だけ値を流す。
        /// 引数なしの <see cref="FinishGame()"/> で結果を作れなかったとき(<see cref="CreateFinalResult"/> の override 忘れ・例外・null)は、
        /// 報告したうえで null を流す(受け取った GameSession が全員同着に置き換えて、先へ進める)。
        /// </summary>
        public Observable<GameResult> OnFinished => _onFinished;

        /// <summary>このミニゲームが制限時間制かどうか。</summary>
        public bool HasTimeLimit => _useTimeLimit;

        /// <summary>本編が進行中(カウントダウン終了〜決着前)かどうか。</summary>
        public bool IsRunning => _isRunning;

        /// <summary>既に決着がついているかどうか。</summary>
        public bool IsFinished => _isFinished;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _countdownRemaining = new ReactiveProperty<int>(_countdownSeconds).AddTo(this);
            _timeRemaining = new ReactiveProperty<float>(_useTimeLimit ? _timeLimitSeconds : 0f).AddTo(this);
            _onFinishing = new Subject<Unit>().AddTo(this);
            _onFinished = new Subject<GameResult>().AddTo(this);
        }

        private void Start()
        {
            PlayAsync(destroyCancellationToken).Forget();
        }

        private async UniTaskVoid PlayAsync(CancellationToken ct)
        {
            OnSceneReady();

            // シーン遷移の幕の裏で読み込まれたときは、幕が開き切ってからカウントダウンを始める
            // (遷移中でなければ、シーンを単体で開いた場合も含めて、待たずに始める)。
            await SceneTransitionCurtain.WaitUntilOpenedAsync(ct);
            await RunCountdownAsync(ct);

            _isRunning = true;
            OnCountdownFinished();

            if (_useTimeLimit)
            {
                await RunTimeLimitAsync(ct);
            }
        }

        private async UniTask RunCountdownAsync(CancellationToken ct)
        {
            for (int remaining = _countdownSeconds; remaining > 0; remaining--)
            {
                _countdownRemaining.Value = remaining;
                await UniTask.Delay(TimeSpan.FromSeconds(CountdownTickIntervalSeconds), cancellationToken: ct);
            }

            _countdownRemaining.Value = 0;
        }

        private async UniTask RunTimeLimitAsync(CancellationToken ct)
        {
            while (!_isFinished && _timeRemaining.Value > 0f)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
                _timeRemaining.Value = Mathf.Max(0f, _timeRemaining.Value - Time.deltaTime);
            }

            if (_isFinished) return;

            OnTimeLimitReached();

            if (!_isFinished)
            {
                ContractGuard.Report(
                    $"[{GetType().Name}] 時間切れの OnTimeLimitReached() の中で FinishGame() が呼ばれませんでした。決着がつかないままゲームが止まります。"
                    + "(OnTimeLimitReached() を override し忘れている場合も、この表示になります)", this);
            }
        }

        /// <summary>
        /// 着順が確定したときにミニゲーム側から呼ぶ。2回目以降の呼び出しは無視される。
        /// 呼んだ瞬間に「FINISH!」演出が始まり(<see cref="OnFinishing"/>)、少し待ってからリザルト画面へ進む(<see cref="OnFinished"/>)。
        /// 結果は、呼んだ時点の <paramref name="result"/> で確定する。演出中にも点数が変わるゲームは、引数なしの <see cref="FinishGame()"/> を使う。
        /// </summary>
        protected void FinishGame(GameResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));

            BeginFinish(() => result);
        }

        /// <summary>
        /// 決着がついたときにミニゲーム側から呼ぶ、結果を後で作る版。2回目以降の呼び出しは無視される。
        /// 「FINISH!」演出と <see cref="OnGameEnded"/> は <see cref="FinishGame(GameResult)"/> と同じく呼んだ瞬間に始まるが、
        /// 結果はリザルト画面へ進む直前(演出が終わった時点)に <see cref="CreateFinalResult"/> を呼んで作る。
        /// 演出中にも点数が変わるゲーム(飛んでいる弾が後から当たる など)向け。<see cref="CreateFinalResult"/> の override が必須で、
        /// 忘れていると、呼んだ瞬間に <see cref="ContractGuard"/> がエラーを報告する(ゲームは全員同着として先へ進む)。
        /// </summary>
        protected void FinishGame()
        {
            if (_isFinished) return;

            if (!OverridesCreateFinalResult())
            {
                ContractGuard.Report(
                    $"[{GetType().Name}] 引数なしの FinishGame() を呼びましたが、CreateFinalResult() を override していません。"
                    + "override して、その中で結果(GameResult)を作って返してください。今回は全員同着として結果画面へ進みます。", this);

                // 報告は済んだので、結果画面へ進む直前にもう一度報告しないよう、CreateFinalResult() は呼ばずに「結果なし」を渡す。
                BeginFinish(() => null);
                return;
            }

            BeginFinish(CreateFinalResultSafely);
        }

        /// <summary>
        /// 決着の共通処理。演出を始め、<c>_finishPresentationSeconds</c> 秒後に <paramref name="resolveResult"/> を呼んで得た結果を流す。
        /// </summary>
        private void BeginFinish(Func<GameResult> resolveResult)
        {
            if (_isFinished) return;

            _isFinished = true;
            _isRunning = false;

            OnGameEnded();
            _onFinishing.OnNext(Unit.Default);
            NotifyFinishedAfterPresentationAsync(resolveResult, destroyCancellationToken).Forget();
        }

        private async UniTaskVoid NotifyFinishedAfterPresentationAsync(Func<GameResult> resolveResult, CancellationToken ct)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0f, _finishPresentationSeconds)), cancellationToken: ct);
            _onFinished.OnNext(resolveResult());
        }

        /// <summary>
        /// <see cref="CreateFinalResult"/> を呼んで結果を作る。中で例外が起きた、または null が返ったときは、報告して null を返す
        /// (「FINISH!」のまま止まらないよう、受け取った GameSession が全員同着に置き換える)。
        /// </summary>
        private GameResult CreateFinalResultSafely()
        {
            GameResult result;
            try
            {
                result = CreateFinalResult();
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                Debug.LogException(exception, this);
                ContractGuard.Report(
                    $"[{GetType().Name}] CreateFinalResult() の中でエラーが起きました(Consoleの、この1つ上のエラーを見てください)。"
                    + "今回は全員同着として結果画面へ進みます。", this);
                return null;
            }

            if (result == null)
            {
                ContractGuard.Report(
                    $"[{GetType().Name}] CreateFinalResult() が null を返しました。GameResult.FromScores などで作った結果を返してください。"
                    + "今回は全員同着として結果画面へ進みます。", this);
            }

            return result;
        }

        /// <summary>継承クラスが <see cref="CreateFinalResult"/> を override しているか。</summary>
        private bool OverridesCreateFinalResult()
        {
            MethodInfo method = GetType().GetMethod(nameof(CreateFinalResult), OverrideLookupFlags, null, Type.EmptyTypes, null);
            return method != null && method.DeclaringType != typeof(MiniGameBase);
        }

        /// <summary>
        /// シーンロード直後(Startのタイミング)に一度だけ呼ばれる。カウントダウン演出より前なので、
        /// プレイヤー配置やカメラ設定など、カウントダウンの裏で準備しておきたい処理はここで行う。
        /// ゲームの流れの中では、シーン遷移の幕が開く前(幕の裏)に呼ばれ、カウントダウンは幕が開き切ってから始まる。
        /// 準備が不要なミニゲームはオーバーライド不要。
        /// </summary>
        protected virtual void OnSceneReady() { }

        /// <summary>
        /// カウントダウン終了後に一度だけ呼ばれる。ここでゲーム本編の進行を開始する。
        /// </summary>
        protected abstract void OnCountdownFinished();

        /// <summary>
        /// 決着がついた瞬間(<see cref="FinishGame"/> が呼ばれた瞬間)に一度だけ呼ばれる。
        /// 「FINISH!」演出が出ている間にプレイヤーが動けてしまわないよう、操作の受付停止などはここで行う。
        /// 不要なミニゲームはオーバーライド不要。
        /// </summary>
        protected virtual void OnGameEnded() { }

        /// <summary>
        /// 制限時間制のミニゲームで時間切れになったときに呼ばれる。
        /// 現在のスコアなどから <see cref="GameResult"/> を組み立て、<b>このメソッドの中で</b> <see cref="FinishGame"/> を呼ぶこと
        /// (呼ばれないと <see cref="ContractGuard"/> がエラーを報告する)。
        /// 制限時間を使うミニゲーム(<c>_useTimeLimit</c> がON)は必ず override する。
        /// </summary>
        protected virtual void OnTimeLimitReached() { }

        /// <summary>
        /// 引数なしの <see cref="FinishGame()"/> を使ったときに、リザルト画面へ進む直前(「FINISH!」の演出が終わった時点)で一度だけ呼ばれる。
        /// その時点のスコアなどから <see cref="GameResult"/> を作って返す。引数なしの <see cref="FinishGame()"/> を使うなら<b>必ず override する</b>。
        /// <see cref="FinishGame(GameResult)"/> で結果を渡した場合は呼ばれない。
        /// </summary>
        protected virtual GameResult CreateFinalResult() => null;
    }
}
