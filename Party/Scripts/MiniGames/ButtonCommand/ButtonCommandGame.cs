using System.Collections.Generic;

using UnityEngine;

using KanKikuchi.AudioManager;
using TMPro;

using Party.AppCore;

using Random = UnityEngine.Random;

namespace Party.ButtonCommand
{
    /// <summary>
    /// 指示ボタン。お題は、ボタン(上・右・下・左)を <c>_commandLength</c> 個(既定4個)並べたもの。
    /// 左から順に全部正しく押し切ると「1回クリア」で、すぐ次のお題に変わる。制限時間(シーンの Use Time Limit。20秒)の中で、クリアした回数を競う。
    /// 違うボタンを押すか、同じフレームに2つ以上のボタンを押すとミスで、そのお題の1つ目から押し直す(止まる時間はない)。
    /// お題の列は全員で共有する(全員が、同じ順番で同じお題を解く)。誰かが先のお題に進むたびに、ランダムに作って足していく。
    /// 時間切れで、クリアした回数をスコア(「◯回」)にして <see cref="MiniGameBase.FinishGame"/> を呼ぶ。同じ回数なら同着。
    /// スティックは使わない。画面は <see cref="ButtonCommandBoard"/> が実行時に組み立てる。
    /// </summary>
    public sealed class ButtonCommandGame : MiniGameBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const int DefaultCommandLength = 4;
        private const int MinCommandLength = 1;
        private const float DefaultMissFeedbackSeconds = 0.5f;
        private const float DefaultClearFeedbackSeconds = 0.6f;
        private const string ScoreUnit = "回";
        // ミスにならない、1フレームに押したボタンの数。
        private const int SinglePressCount = 1;
        private const int NoPress = 0;
        private const int FirstStep = 0;
        // 単独トップの人がいない(同じ回数で並んでいる)ことを表す。
        private const int NoPlayer = -1;
        // STARTのフレームがまだ来ていない(カウントダウン中)ことを表す。
        private const int NotStartedFrame = -1;

        // お題に使うボタン。入力も、この4つだけを見る。
        private static readonly ControllerInput[] CommandButtons =
        {
            ControllerInput.ButtonUp, ControllerInput.ButtonRight, ControllerInput.ButtonDown, ControllerInput.ButtonLeft,
        };

        [Header("ルール")]
        [SerializeField, Min(MinCommandLength), Tooltip("1題のボタンの数。")]
        private int _commandLength = DefaultCommandLength;

        [Header("見せる秒数")]
        [SerializeField, Tooltip("ミスしたときに「×」を見せる秒数。見せているあいだも、すぐ押し直せる。")]
        private float _missFeedbackSeconds = DefaultMissFeedbackSeconds;
        [SerializeField, Tooltip("1題クリアしたときに「クリア!」を見せる秒数。次のお題には、すぐ変わる。")]
        private float _clearFeedbackSeconds = DefaultClearFeedbackSeconds;

        [Header("見た目")]
        [SerializeField, Tooltip("列を塗るプレイヤーカラー。未設定なら白になる。")]
        private PlayerColorPalette _palette;
        [SerializeField, Tooltip("文字のフォント。未設定なら TextMesh Pro の既定のフォントを使う。")]
        private TMP_FontAsset _font;
        [SerializeField, Tooltip("お題のボタンの丸の画像(Overview の操作の図と同じ GuideButton)。未設定なら四角になる。")]
        private Sprite _buttonSprite;

        [Header("効果音(空なら鳴らさない)")]
        [SerializeField, Tooltip("正しいボタンを1つ押したとき。お題の最後のボタンでは鳴らさず、クリアの音だけを鳴らす。")]
        private AudioClip _stepSe;
        [SerializeField, Tooltip("ミスしたとき(違うボタン・同時押し)。")]
        private AudioClip _missSe;
        [SerializeField, Tooltip("1題クリアしたとき。")]
        private AudioClip _clearSe;
        [SerializeField, Tooltip("クリアした回数で、誰かが単独トップになったとき(トップのまま回数を増やしても鳴らさない)。")]
        private AudioClip _takeLeadSe;

        // 全員で共有するお題の列。i 番目は、i 回クリアした人が解いているお題。
        private readonly List<ControllerInput[]> _commands = new();
        private ButtonCommandBoard _board;
        private PlayerAgent[] _agents;
        private int _playerCount;
        // プレイヤーごとの、クリアした回数(= 今解いているお題の番号)。
        private int[] _clearCounts;
        // プレイヤーごとの、今のお題で正しく押し終えたボタンの数。
        private int[] _pressedSteps;
        private int _soleLeader = NoPlayer;
        private int _startFrame = NotStartedFrame;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>参加人数分の列を組み立てる。お題は、STARTの瞬間に出す。</summary>
        protected override void OnSceneReady()
        {
            if (!HasTimeLimit)
            {
                Debug.LogWarning(
                    "[ButtonCommandGame] Use Time Limit がOFFです。このゲームは制限時間で終わるので、ButtonCommandGame の Inspector でONにしてください(20秒)。", this);
            }

            if (_palette == null)
            {
                Debug.LogWarning("[ButtonCommandGame] Palette が未設定です。列が白になります。", this);
            }

            if (_buttonSprite == null)
            {
                Debug.LogWarning("[ButtonCommandGame] Button Sprite が未設定です。お題のボタンが四角になります。", this);
            }

            _playerCount = GameSession.Instance.PlayerCount;
            _agents = new PlayerAgent[_playerCount];
            for (int i = 0; i < _playerCount; i++)
            {
                _agents[i] = PlayerAgentRepository.Instance.PlayerAgents[i];
            }

            _clearCounts = new int[_playerCount];
            _pressedSteps = new int[_playerCount];

            _board = new ButtonCommandBoard(transform, _playerCount, _commandLength, _palette, _font, _buttonSprite);
        }

        /// <summary>STARTの瞬間。全員に、1つ目のお題を出す。</summary>
        protected override void OnCountdownFinished()
        {
            _startFrame = Time.frameCount;
            for (int i = 0; i < _playerCount; i++)
            {
                _board.GetLane(i).ShowCommand(GetCommand(_clearCounts[i]));
            }
        }

        /// <summary>時間切れ。クリアした回数をスコアにして決着させる(同じ回数なら同着)。</summary>
        protected override void OnTimeLimitReached()
        {
            Dictionary<int, float> scores = new(_playerCount);
            for (int i = 0; i < _playerCount; i++)
            {
                scores[i] = _clearCounts[i];
            }

            FinishGame(GameResult.FromScores(scores, ScoreUnit));
        }

        /// <summary>決着の瞬間。次に押す場所の枠を消す(入力は、<see cref="MiniGameBase.IsRunning"/> が false になるので、<see cref="Update"/> で止まる)。</summary>
        protected override void OnGameEnded()
        {
            for (int i = 0; i < _playerCount; i++)
            {
                _board.GetLane(i).StopCursor();
            }
        }

        /// <summary>
        /// 全員の入力を、毎フレーム読む。同じフレームに押したボタンの数を数えるため、R3の購読ではなく <see cref="PlayerAgent.WasPressedThisFrame"/> で読む。
        /// STARTのフレームの押下は数えない(お題が見える前に押したものなので)。
        /// </summary>
        private void Update()
        {
            if (!IsRunning || Time.frameCount == _startFrame) return;

            bool hasCleared = false;
            for (int i = 0; i < _playerCount; i++)
            {
                hasCleared |= HandleInput(i);
            }

            // 同じフレームに何人かがクリアしても、トップはまとめて1回だけ調べ直す(一瞬だけのトップで音を鳴らさないため)。
            if (hasCleared) UpdateSoleLeader();
        }

        /// <summary>1人分の、このフレームの押下を判定する。1題クリアしたら true を返す。</summary>
        private bool HandleInput(int playerIndex)
        {
            int pressedCount = CountPressedButtons(_agents[playerIndex], out ControllerInput pressedButton);
            if (pressedCount == NoPress) return false;

            ControllerInput[] command = GetCommand(_clearCounts[playerIndex]);
            // 同じフレームに2つ以上押したら、正しいボタンを含んでいてもミスにする(連打で得をさせないため)。
            bool isCorrect = pressedCount == SinglePressCount && pressedButton == command[_pressedSteps[playerIndex]];
            if (!isCorrect)
            {
                Miss(playerIndex);
                return false;
            }

            _pressedSteps[playerIndex]++;
            if (_pressedSteps[playerIndex] < command.Length)
            {
                _board.GetLane(playerIndex).ShowStep(_pressedSteps[playerIndex]);
                PlaySe(_stepSe);
                return false;
            }

            Clear(playerIndex);
            return true;
        }

        /// <summary>ミス。そのお題の1つ目から押し直しにする。</summary>
        private void Miss(int playerIndex)
        {
            _pressedSteps[playerIndex] = FirstStep;
            _board.GetLane(playerIndex).ShowMiss(_missFeedbackSeconds);
            PlaySe(_missSe);
        }

        /// <summary>1題クリア。回数を増やして、次のお題に変える。</summary>
        private void Clear(int playerIndex)
        {
            _clearCounts[playerIndex]++;
            _pressedSteps[playerIndex] = FirstStep;

            int clearCount = _clearCounts[playerIndex];
            _board.GetLane(playerIndex).ShowClear(clearCount, GetCommand(clearCount), _clearFeedbackSeconds);
            PlaySe(_clearSe);
        }

        /// <summary>
        /// 単独トップの人を調べ直し、その人のクリア数を金色にする。
        /// 単独トップが新しく決まったら(同点から抜け出した・入れ替わった)、音を鳴らす。
        /// </summary>
        private void UpdateSoleLeader()
        {
            int leader = FindSoleLeader();
            bool hasTakenLead = leader != NoPlayer && leader != _soleLeader;
            _soleLeader = leader;

            for (int i = 0; i < _playerCount; i++)
            {
                _board.GetLane(i).SetLeader(i == leader);
            }

            if (hasTakenLead) PlaySe(_takeLeadSe);
        }

        /// <summary>クリアした回数が、ほかの全員より多い人。いちばん多い回数で2人以上が並んでいたら <see cref="NoPlayer"/>。</summary>
        private int FindSoleLeader()
        {
            int leader = 0;
            bool isTied = false;
            for (int i = 1; i < _playerCount; i++)
            {
                if (_clearCounts[i] > _clearCounts[leader])
                {
                    leader = i;
                    isTied = false;
                }
                else if (_clearCounts[i] == _clearCounts[leader])
                {
                    isTied = true;
                }
            }

            return isTied ? NoPlayer : leader;
        }

        /// <summary><paramref name="index"/> 番目のお題。まだ作っていなければ、そこまでランダムに作って足す(全員で同じ列を使う)。</summary>
        private ControllerInput[] GetCommand(int index)
        {
            while (_commands.Count <= index)
            {
                _commands.Add(CreateRandomCommand());
            }

            return _commands[index];
        }

        /// <summary>ボタンを <c>_commandLength</c> 個、ランダムに並べたお題を作る。同じボタンが続いてもよい。</summary>
        private ControllerInput[] CreateRandomCommand()
        {
            ControllerInput[] command = new ControllerInput[_commandLength];
            for (int i = 0; i < command.Length; i++)
            {
                command[i] = CommandButtons[Random.Range(0, CommandButtons.Length)];
            }

            return command;
        }

        /// <summary>
        /// このフレームに押されたボタン(上・右・下・左)の数を返す。
        /// <paramref name="pressedButton"/> には、押されたボタンのうち最後に見つけたものが入る(押したのが1つだけのときに使う)。
        /// </summary>
        private static int CountPressedButtons(PlayerAgent agent, out ControllerInput pressedButton)
        {
            pressedButton = default;
            int pressedCount = NoPress;
            for (int i = 0; i < CommandButtons.Length; i++)
            {
                if (!agent.WasPressedThisFrame(CommandButtons[i])) continue;

                pressedCount++;
                pressedButton = CommandButtons[i];
            }

            return pressedCount;
        }

        private static void PlaySe(AudioClip clip)
        {
            if (clip == null) return;

            SEManager.Instance.Play(clip);
        }
    }
}
