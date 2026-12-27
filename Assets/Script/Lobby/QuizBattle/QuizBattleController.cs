using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Outbreak.Game.Workflow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby.QuizBattle
{
    /// <summary>
    /// Age of War (Cuoc Chien Xuyen The Ky) x OUTBREAK Quiz controller.
    /// Full-screen 70% 2D Battlefield + 30% Command Bar & Compact Quiz Popup.
    /// </summary>
    public class QuizBattleController : MonoBehaviour
    {
        [Header("Root & Views")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private GameObject setupView;
        [SerializeField] private GameObject battleView;
        [SerializeField] private GameObject resultView;

        [Header("Setup Controls")]
        [SerializeField] private Button btnStartBotEasy;
        [SerializeField] private Button btnStartBotMedium;
        [SerializeField] private Button btnStartBotHard;
        [SerializeField] private Button btnStartPvp;
        [SerializeField] private Button btnClose;

        [Header("Battle HUD")]
        [SerializeField] private TMP_Text txtMatchTimer;
        [SerializeField] private TMP_Text txtSelfStats;
        [SerializeField] private TMP_Text txtOpponentStats;
        [SerializeField] private Image imgSelfHpFill;
        [SerializeField] private Image imgSelfXpFill;
        [SerializeField] private Image imgOpponentHpFill;
        [SerializeField] private Image imgOpponentXpFill;
        [SerializeField] private TMP_Text txtStatus;

        [Header("Compact Quiz Popup (slides in when catching falling card)")]
        [SerializeField] private GameObject questionPopup;
        [SerializeField] private TMP_Text txtQuestionTimer;
        [SerializeField] private TMP_Text txtQuestion;
        [SerializeField] private Button[] optionButtons;
        [SerializeField] private TMP_Text[] optionLabels;

        [Header("Command Bar (3 Units + Turret + Evolve + Special)")]
        [SerializeField] private Button btnSpawnNurse;
        [SerializeField] private Button btnSpawnSoldier;
        [SerializeField] private Button btnSpawnOutbreak;
        [SerializeField] private Button btnUpgradeTurret;
        [SerializeField] private TMP_Text txtTurretBtn;
        [SerializeField] private Button btnEvolveAge;
        [SerializeField] private TMP_Text txtEvolveBtn;
        [SerializeField] private Button btnSpecial;
        [SerializeField] private TMP_Text txtSpecialBtn;

        [Header("Result View")]
        [SerializeField] private TMP_Text txtResultTitle;
        [SerializeField] private TMP_Text txtResultSummary;
        [SerializeField] private Button btnPlayAgain;

        public event Action<QuizUnitType> OnLocalUnitSpawned;
        public event Action OnLocalTurretUpgraded;
        public event Action OnLocalAgeEvolved;
        public event Action OnLocalSpecialTriggered;
        public event Action<bool> OnLocalPvpReadyChanged;
        public event Action OnLocalPvpForfeited;
        public event Action<int, QuizStationState> OnLocalStationStateChanged;
        public event Action OnModalClosed;
        public event Action<bool> OnSpecialVisualTriggered; // isSelf
        public event Action<bool> OnTurretFired; // isSelf
        public event Action<bool, float> OnTurretShotVfx; // isSelf, targetXNorm
        public event Action<float, string, Color, bool> OnCombatVfx; // xNorm, label, color, spawnBurst
        public event Action<QuizBattleSfx> OnSfxRequested;

        public QuizBattlePlayerState Self { get; } = new QuizBattlePlayerState();
        public QuizBattlePlayerState Opponent { get; } = new QuizBattlePlayerState();
        public IReadOnlyList<BattleUnitInstance> ActiveUnits => _units;
        public bool IsMatchActive { get; private set; }
        public bool IsPvpMode { get; private set; }
        public bool IsWaitingForPvp { get; private set; }
        public int ActiveStationIndex { get; private set; } = -1;
        public bool CanPickQuestion => IsMatchActive && _currentQuestion == null;
        public int SelfTrainingCount => _selfQueue.Count;
        public float SelfTrainingRemaining => _selfQueue.Count > 0 ? Mathf.Max(0f, _selfTrainTimer) : 0f;
        public QuizUnitType SelfTrainingType => _selfQueue.Count > 0 ? _selfQueue.Peek() : QuizUnitType.Nurse;
        public float SelfTrainingProgress => _selfQueue.Count > 0
            ? 1f - Mathf.Clamp01(_selfTrainTimer / QuizBattleRules.GetTrainDuration(_selfQueue.Peek()))
            : 0f;

        private readonly List<BattleUnitInstance> _units = new List<BattleUnitInstance>();
        private readonly Queue<QuizUnitType> _selfQueue = new Queue<QuizUnitType>();
        private readonly Queue<QuizUnitType> _oppQueue = new Queue<QuizUnitType>();
        private float _selfTrainTimer;
        private float _oppTrainTimer;
        private readonly List<QuizQuestionData> _answeredQuestions = new List<QuizQuestionData>();
        private readonly List<int> _selectedAnswers = new List<int>();

        private QuizSessionData _session;
        private readonly List<QuizQuestionData> _shuffledDeck = new List<QuizQuestionData>();
        private QuizQuestionData _currentQuestion;
        private QuizCardDifficulty _currentDifficulty;
        private int _nextUnitId = 1;
        private int _questionCursor;
        private float _matchTimer;
        private float _questionTimer;
        private float _questionElapsed;
        private bool _isLoading;

        private int _botDifficulty = 1;
        private float _botThinkTimer;
        private PlayerInputLockScope _inputLockScope;

        private void Awake()
        {
            Bind(btnStartBotEasy, () => _ = StartBotMatchAsync(0));
            Bind(btnStartBotMedium, () => _ = StartBotMatchAsync(1));
            Bind(btnStartBotHard, () => _ = StartBotMatchAsync(2));
            Bind(btnStartPvp, TogglePvpReady);
            Bind(btnClose, Close);
            Bind(btnPlayAgain, ShowSetupView);

            Bind(btnSpawnNurse, () => TrySpawnUnit(true, QuizUnitType.Nurse, broadcast: true));
            Bind(btnSpawnSoldier, () => TrySpawnUnit(true, QuizUnitType.Soldier, broadcast: true));
            Bind(btnSpawnOutbreak, () => TrySpawnUnit(true, QuizUnitType.Outbreak, broadcast: true));
            Bind(btnUpgradeTurret, () => TryUpgradeTurret(true, broadcast: true));
            Bind(btnEvolveAge, () => TryEvolveAge(true, broadcast: true));
            Bind(btnSpecial, () => TryTriggerSpecial(true, broadcast: true));

            if (optionButtons != null)
            {
                for (int i = 0; i < optionButtons.Length; i++)
                {
                    int idx = i;
                    Bind(optionButtons[i], () => SubmitAnswer(idx));
                }
            }

            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void Update()
        {
            if (!IsMatchActive) return;

            float dt = Time.deltaTime;
            _matchTimer = Mathf.Max(0f, _matchTimer - dt);

            // Low passive Bio-Points trickle (Quiz cards are the primary income)
            Self.bioPoints += QuizBattleRules.PassiveBpPerSecond * dt;
            Opponent.bioPoints += QuizBattleRules.PassiveBpPerSecond * dt;
            Self.specialCooldown = Mathf.Max(0f, Self.specialCooldown - dt);
            Opponent.specialCooldown = Mathf.Max(0f, Opponent.specialCooldown - dt);

            if (_currentQuestion != null)
            {
                _questionElapsed += dt;
                _questionTimer -= dt;
                if (txtQuestionTimer != null) txtQuestionTimer.text = $"{Mathf.CeilToInt(Mathf.Max(0f, _questionTimer))}s";
                if (_questionTimer <= 0f) SubmitAnswer(-1);
            }

            TickTrainingQueue(true, dt);
            TickTrainingQueue(false, dt);
            TickBattleLane(dt);
            TickTurret(Self, true, dt);
            TickTurret(Opponent, false, dt);
            if (!IsPvpMode) TickBot(dt);

            if (Self.IsDefeated || Opponent.IsDefeated || _matchTimer <= 0f)
            {
                _ = EndMatchAsync();
                return;
            }

            RefreshBattleUI();
        }

        public void Open(PlayerController player = null, int stationIndex = 0)
        {
            ReleaseInputLock();
            ActiveStationIndex = stationIndex;
            var localPlayer = player != null ? player : FindLocalPlayerController();
            _inputLockScope = new PlayerInputLockScope(localPlayer, lockMovement: true);

            if (modalRoot != null) modalRoot.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ShowSetupView();
            EmitStationState(QuizStationState.Menu);
        }

        public void Close()
        {
            if (IsWaitingForPvp)
            {
                IsWaitingForPvp = false;
                OnLocalPvpReadyChanged?.Invoke(false);
            }
            if (IsMatchActive && IsPvpMode)
                OnLocalPvpForfeited?.Invoke();

            EmitStationState(QuizStationState.Idle);
            ActiveStationIndex = -1;
            IsMatchActive = false;
            _currentQuestion = null;
            _units.Clear();
            _selfQueue.Clear();
            _oppQueue.Clear();
            _selfTrainTimer = 0f;
            _oppTrainTimer = 0f;
            ReleaseInputLock();
            if (modalRoot != null) modalRoot.SetActive(false);
            OnModalClosed?.Invoke();
        }

        private void EmitStationState(QuizStationState state)
        {
            if (ActiveStationIndex >= 0)
                OnLocalStationStateChanged?.Invoke(ActiveStationIndex, state);
        }

        private void OnDisable()
        {
            IsMatchActive = false;
            IsWaitingForPvp = false;
            _currentQuestion = null;
            _units.Clear();
            _selfQueue.Clear();
            _oppQueue.Clear();
            _selfTrainTimer = 0f;
            _oppTrainTimer = 0f;
            ReleaseInputLock();
        }

        private void ReleaseInputLock()
        {
            if (_inputLockScope == null) return;
            _inputLockScope.Dispose();
            _inputLockScope = null;
        }

        private static PlayerController FindLocalPlayerController()
        {
            var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null && (players[i].HasInputAuthority || players[i].Object == null || !players[i].Object.IsValid))
                    return players[i];
            }
            return null;
        }

        public async Task StartBotMatchAsync(int botDifficulty)
        {
            _botDifficulty = Mathf.Clamp(botDifficulty, 0, 2);
            await BeginMatchAsync(isPvp: false);
        }

        public void StartCustomBotMatch(QuizSessionData customSession, int botDifficulty)
        {
            if (customSession?.questions == null || customSession.questions.Length == 0) return;
            _botDifficulty = Mathf.Clamp(botDifficulty, 0, 2);
            _session = customSession;
            _shuffledDeck.Clear();
            _shuffledDeck.AddRange(customSession.questions);
            ShuffleDeck();
            _questionCursor = 0;

            IsPvpMode = false;
            Self.Reset();
            Opponent.Reset();
            _units.Clear();
            _selfQueue.Clear();
            _oppQueue.Clear();
            _selfTrainTimer = 0f;
            _oppTrainTimer = 0f;
            _answeredQuestions.Clear();
            _selectedAnswers.Clear();
            _currentQuestion = null;
            _matchTimer = QuizBattleRules.MatchDurationSeconds;
            _botThinkTimer = 2.5f;
            IsMatchActive = true;
            EmitStationState(QuizStationState.PlayingBot);

            SetView(setup: false, battle: true, result: false);
            if (questionPopup != null) questionPopup.SetActive(false);
            SetStatus($"AI Study Match ready ({customSession.questions.Length} questions)! Catch cards & defeat the Bot!");
            RefreshBattleUI();
        }

        public async Task StartPvpMatchAsync() => await BeginMatchAsync(isPvp: true);

        public void TogglePvpReady()
        {
            if (IsMatchActive || _isLoading) return;
            if (OnLocalPvpReadyChanged == null)
            {
                SetStatus("1v1 requires an active Lobby room with QuizBattleNetworkBridge.");
                return;
            }

            IsWaitingForPvp = !IsWaitingForPvp;
            OnLocalPvpReadyChanged.Invoke(IsWaitingForPvp);
            EmitStationState(IsWaitingForPvp ? QuizStationState.WaitingPvp : QuizStationState.Menu);
            SetStatus(IsWaitingForPvp
                ? "Waiting for opponent... (1/2) — Click 1v1 again to cancel"
                : "1v1 search cancelled.");
        }

        public void StartMatchedPvpFromNetwork()
        {
            IsWaitingForPvp = false;
            _ = BeginMatchAsync(isPvp: true);
        }

        public void ReceiveRemoteForfeit()
        {
            if (!IsMatchActive || !IsPvpMode) return;
            Opponent.hp = 0f;
            SetStatus("Opponent forfeited! Victory!");
            _ = EndMatchAsync();
        }

        public void PickDifficulty(QuizCardDifficulty difficulty)
        {
            if (!CanPickQuestion || _shuffledDeck.Count == 0) return;

            if (_questionCursor >= _shuffledDeck.Count)
            {
                ShuffleDeck();
                _questionCursor = 0;
            }

            _currentDifficulty = difficulty;
            _currentQuestion = _shuffledDeck[_questionCursor++];
            _questionElapsed = 0f;
            _questionTimer = QuizBattleRules.BaseQuestionSeconds;
            OnSfxRequested?.Invoke(QuizBattleSfx.CardCatch);

            if (questionPopup != null) questionPopup.SetActive(true);
            if (txtQuestion != null) txtQuestion.text = $"[{difficulty.ToString().ToUpper()}] {_currentQuestion.question}";

            if (optionLabels != null && _currentQuestion.options != null)
            {
                for (int i = 0; i < optionLabels.Length; i++)
                {
                    bool valid = i < _currentQuestion.options.Length;
                    if (optionButtons != null && i < optionButtons.Length && optionButtons[i] != null)
                        optionButtons[i].gameObject.SetActive(valid);
                    if (valid && optionLabels[i] != null)
                        optionLabels[i].text = _currentQuestion.options[i];
                }
            }
        }

        // Remote PvP hooks
        public void ReceiveRemoteUnit(QuizUnitType type) { if (IsMatchActive && IsPvpMode) SpawnUnitDirect(false, type); }
        public void ReceiveRemoteTurret() { if (IsMatchActive && IsPvpMode && Opponent.turretLevel < Opponent.age) Opponent.turretLevel++; }
        public void ReceiveRemoteEvolve() { if (IsMatchActive && IsPvpMode) ApplyEvolve(Opponent); }
        public void ReceiveRemoteSpecial() { if (IsMatchActive && IsPvpMode) ApplySpecial(false); }

        private async Task BeginMatchAsync(bool isPvp)
        {
            if (_isLoading) return;
            _isLoading = true;
            SetStatus("Loading quiz pool from server...");

            try
            {
                _session = ApiManager.Instance != null
                    ? await ApiManager.Instance.GetQuizSessionAsync(string.Empty, useAi: false, count: 30)
                    : null;

                if (_session?.questions == null || _session.questions.Length == 0)
                {
                    SetStatus("Cannot connect to server. Please try again.");
                    return;
                }

                IsPvpMode = isPvp;
                Self.Reset();
                Opponent.Reset();
                _units.Clear();
                _selfQueue.Clear();
                _oppQueue.Clear();
                _selfTrainTimer = 0f;
                _oppTrainTimer = 0f;
                _answeredQuestions.Clear();
                _selectedAnswers.Clear();
                _currentQuestion = null;
                if (_shuffledDeck.Count == 0 || _questionCursor >= _shuffledDeck.Count)
                {
                    _shuffledDeck.Clear();
                    _shuffledDeck.AddRange(_session.questions);
                    ShuffleDeck();
                    _questionCursor = 0;
                }
                _matchTimer = QuizBattleRules.MatchDurationSeconds;
                _botThinkTimer = 2.5f;
                IsMatchActive = true;
                EmitStationState(isPvp ? QuizStationState.PlayingPvp : QuizStationState.PlayingBot);

                SetView(setup: false, battle: true, result: false);
                if (questionPopup != null) questionPopup.SetActive(false);
                SetStatus("Catch falling question cards to earn BP & XP, deploy units, and destroy the enemy base!");
                RefreshBattleUI();
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void ShuffleDeck()
        {
            for (int i = _shuffledDeck.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (_shuffledDeck[i], _shuffledDeck[j]) = (_shuffledDeck[j], _shuffledDeck[i]);
            }
        }

        private void SubmitAnswer(int selectedIndex)
        {
            if (!IsMatchActive || _currentQuestion == null) return;

            bool correct = selectedIndex == _currentQuestion.correctIndex;
            _answeredQuestions.Add(_currentQuestion);
            _selectedAnswers.Add(selectedIndex);

            if (correct)
            {
                Self.correctCount++;
                Self.streak++;
                var (bp, xp) = QuizBattleRules.GetQuizReward(_currentDifficulty, _questionElapsed, Self.streak);
                Self.bioPoints += bp;
                Self.xp += xp;
                OnSfxRequested?.Invoke(QuizBattleSfx.AnswerCorrect);
                SetStatus($"Correct! +{bp} BP, +{xp} XP (Streak x{Self.streak})");
            }
            else
            {
                Self.wrongCount++;
                Self.streak = 0;
                OnSfxRequested?.Invoke(QuizBattleSfx.AnswerWrong);
                SetStatus(selectedIndex < 0 ? "Time up! Streak reset." : "Wrong answer! Streak reset.");
            }

            _currentQuestion = null;
            if (questionPopup != null) questionPopup.SetActive(false);
            RefreshBattleUI();
        }

        private bool TrySpawnUnit(bool isSelf, QuizUnitType type, bool broadcast)
        {
            if (!IsMatchActive) return false;
            var actor = isSelf ? Self : Opponent;
            var queue = isSelf ? _selfQueue : _oppQueue;
            var def = QuizBattleRules.GetUnit(type);

            if (actor.bioPoints < def.Cost) return false;
            if (queue.Count >= QuizBattleRules.MaxTrainingQueue) return false;
            if (CountUnits(isSelf) + queue.Count >= QuizBattleRules.MaxUnitsPerSide) return false;

            actor.bioPoints -= def.Cost;
            if (queue.Count == 0)
            {
                float dur = QuizBattleRules.GetTrainDuration(type);
                if (isSelf) _selfTrainTimer = dur;
                else _oppTrainTimer = dur;
            }
            queue.Enqueue(type);

            if (isSelf)
                SetStatus($"Training {def.Label} ({queue.Count}/{QuizBattleRules.MaxTrainingQueue})...");
            return true;
        }

        private void TickTrainingQueue(bool isSelf, float dt)
        {
            var queue = isSelf ? _selfQueue : _oppQueue;
            if (queue.Count == 0) return;

            if (isSelf) _selfTrainTimer -= dt;
            else _oppTrainTimer -= dt;

            float remaining = isSelf ? _selfTrainTimer : _oppTrainTimer;
            if (remaining > 0f) return;

            var readyType = queue.Dequeue();
            SpawnUnitDirect(isSelf, readyType);
            if (isSelf)
            {
                OnSfxRequested?.Invoke(QuizBattleSfx.UnitSpawn);
                if (IsPvpMode) OnLocalUnitSpawned?.Invoke(readyType);
            }

            if (queue.Count > 0)
            {
                float nextDur = QuizBattleRules.GetTrainDuration(queue.Peek());
                if (isSelf) _selfTrainTimer = nextDur;
                else _oppTrainTimer = nextDur;
            }
        }

        private void SpawnUnitDirect(bool isSelf, QuizUnitType type)
        {
            var actor = isSelf ? Self : Opponent;
            _units.Add(QuizBattleRules.CreateUnit(_nextUnitId++, type, isSelf, actor.age));
        }

        private bool TryUpgradeTurret(bool isSelf, bool broadcast)
        {
            if (!IsMatchActive) return false;
            var actor = isSelf ? Self : Opponent;
            if (actor.turretLevel >= actor.age) return false;
            int cost = QuizBattleRules.GetTurretUpgradeCost(actor.turretLevel);
            if (actor.bioPoints < cost) return false;

            actor.bioPoints -= cost;
            actor.turretLevel++;
            if (isSelf)
            {
                OnSfxRequested?.Invoke(QuizBattleSfx.TurretUpgrade);
                SetStatus($"Base Turret upgraded to Lv.{actor.turretLevel}!");
                if (broadcast) OnLocalTurretUpgraded?.Invoke();
            }
            return true;
        }

        private bool TryEvolveAge(bool isSelf, bool broadcast)
        {
            if (!IsMatchActive) return false;
            var actor = isSelf ? Self : Opponent;
            int needXp = QuizBattleRules.GetEvolveXpCost(actor.age);
            if (actor.age >= 3 || actor.xp < needXp) return false;

            actor.xp -= needXp;
            ApplyEvolve(actor);
            if (isSelf)
            {
                OnSfxRequested?.Invoke(QuizBattleSfx.AgeEvolve);
                SetStatus($"Upgraded to {QuizBattleRules.GetAgeName(actor.age)}!");
                if (broadcast) OnLocalAgeEvolved?.Invoke();
            }
            return true;
        }

        private static void ApplyEvolve(QuizBattlePlayerState actor)
        {
            if (actor.age >= 3) return;
            actor.age++;
            float oldMax = actor.maxHp;
            actor.maxHp = QuizBattleRules.GetBaseMaxHp(actor.age);
            actor.hp = Mathf.Min(actor.maxHp, actor.hp + (actor.maxHp - oldMax));
        }

        private bool TryTriggerSpecial(bool isSelf, bool broadcast)
        {
            if (!IsMatchActive) return false;
            var actor = isSelf ? Self : Opponent;
            if (actor.specialCooldown > 0f) return false;

            actor.specialCooldown = QuizBattleRules.SpecialCooldownSeconds;
            ApplySpecial(isSelf);
            if (isSelf)
            {
                OnSfxRequested?.Invoke(QuizBattleSfx.SpecialBarrage);
                SetStatus("BIO-SANITIZE BARRAGE deployed across the lane!");
                if (broadcast) OnLocalSpecialTriggered?.Invoke();
            }
            return true;
        }

        private void ApplySpecial(bool isSelf)
        {
            var actor = isSelf ? Self : Opponent;
            float dmg = QuizBattleRules.GetSpecialDamage(actor.age);
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].isSelf != isSelf)
                {
                    _units[i].hp -= dmg;
                    _units[i].hitFlashTimer = 0.25f;
                }
            }
            OnSpecialVisualTriggered?.Invoke(isSelf);
        }

        private void TickBattleLane(float dt)
        {
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                u.hitFlashTimer = Mathf.Max(0f, u.hitFlashTimer - dt);
                if (u.poisonRemainingSeconds > 0f)
                {
                    u.poisonRemainingSeconds = Mathf.Max(0f, u.poisonRemainingSeconds - dt);
                    u.hp -= u.poisonDps * dt;
                }
                u.attackTimer -= dt;
                u.isEngaged = false;

                // Doctor/Nurse: heals injured ally in range, OR throws poison at enemies (instant damage + Poison DoT)
                if (u.isHealer)
                {
                    var ally = FindInjuredAllyInRange(u);
                    if (ally != null)
                    {
                        u.isEngaged = true;
                        if (u.attackTimer <= 0f)
                        {
                            ally.hp = Mathf.Min(ally.maxHp, ally.hp + u.attack);
                            OnCombatVfx?.Invoke(ally.x, $"+{Mathf.RoundToInt(u.attack)} HP", new Color(0.2f, 1f, 0.65f), true);
                            u.attackTimer = u.attackCooldown;
                        }
                        continue;
                    }
                }

                var enemy = FindClosestEnemyInRange(u);
                if (enemy != null)
                {
                    u.isEngaged = true;
                    if (u.attackTimer <= 0f)
                    {
                        enemy.hp -= u.attack;
                        enemy.hitFlashTimer = 0.15f;
                        if (u.isHealer)
                        {
                            enemy.poisonRemainingSeconds = 4f;
                            enemy.poisonDps = 4f * QuizBattleRules.GetAgeStatMultiplier(u.age);
                            OnCombatVfx?.Invoke(enemy.x, $"-{Mathf.RoundToInt(u.attack)} POISON", new Color(0.55f, 1f, 0.25f), true);
                        }
                        else
                        {
                            OnCombatVfx?.Invoke(enemy.x, $"-{Mathf.RoundToInt(u.attack)}", new Color(1f, 0.35f, 0.35f), false);
                        }
                        u.attackTimer = u.attackCooldown;
                    }
                    continue;
                }

                float enemyBaseX = u.isSelf ? QuizBattleRules.BaseRightX : QuizBattleRules.BaseLeftX;
                if (Mathf.Abs(enemyBaseX - u.x) <= u.range + 0.03f)
                {
                    u.isEngaged = true;
                    if (u.attackTimer <= 0f)
                    {
                        var enemyBase = u.isSelf ? Opponent : Self;
                        enemyBase.hp = Mathf.Max(0f, enemyBase.hp - u.attack);
                        OnCombatVfx?.Invoke(enemyBaseX, $"-{Mathf.RoundToInt(u.attack)}", new Color(1f, 0.5f, 0.2f), false);
                        u.attackTimer = u.attackCooldown;
                    }
                    continue;
                }

                float dir = u.isSelf ? 1f : -1f;
                u.x = Mathf.Clamp(u.x + dir * u.speed * dt, QuizBattleRules.BaseLeftX, QuizBattleRules.BaseRightX);
            }

            // Cleanup dead units & grant kill bounty
            for (int i = _units.Count - 1; i >= 0; i--)
            {
                if (_units[i].hp > 0f) continue;
                var killer = _units[i].isSelf ? Opponent : Self;
                killer.bioPoints += QuizBattleRules.KillBountyBp;
                killer.xp += QuizBattleRules.KillBountyXp;
                _units.RemoveAt(i);
            }
        }

        private void TickTurret(QuizBattlePlayerState owner, bool isSelf, float dt)
        {
            if (owner.turretLevel <= 0) return;
            owner.turretTimer -= dt;
            if (owner.turretTimer > 0f) return;

            float baseX = isSelf ? QuizBattleRules.BaseLeftX : QuizBattleRules.BaseRightX;
            BattleUnitInstance target = null;
            float bestDist = QuizBattleRules.TurretRange;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.isSelf == isSelf || u.hp <= 0f) continue;
                float d = Mathf.Abs(u.x - baseX);
                if (d < bestDist) { bestDist = d; target = u; }
            }

            if (target != null)
            {
                float dmg = QuizBattleRules.GetTurretDamage(owner.turretLevel);
                target.hp -= dmg;
                target.hitFlashTimer = 0.15f;
                owner.turretTimer = 1.15f;
                OnTurretFired?.Invoke(isSelf);
                OnTurretShotVfx?.Invoke(isSelf, target.x);
                OnCombatVfx?.Invoke(target.x, $"-{Mathf.RoundToInt(dmg)}", new Color(0f, 0.92f, 1f), false);
            }
        }

        private void TickBot(float dt)
        {
            _botThinkTimer -= dt;
            if (_botThinkTimer > 0f) return;

            var (accuracy, minDelay, maxDelay) = QuizBattleRules.GetBotProfile(_botDifficulty);
            _botThinkTimer = UnityEngine.Random.Range(minDelay, maxDelay);

            if (UnityEngine.Random.value <= accuracy)
            {
                var diff = (QuizCardDifficulty)UnityEngine.Random.Range(0, 3);
                Opponent.correctCount++;
                Opponent.streak++;
                var (bp, xp) = QuizBattleRules.GetQuizReward(diff, minDelay + 1f, Opponent.streak);
                Opponent.bioPoints += bp;
                Opponent.xp += xp;
            }
            else
            {
                Opponent.wrongCount++;
                Opponent.streak = 0;
            }

            TryEvolveAge(false, broadcast: false);
            if (Opponent.turretLevel < Opponent.age && UnityEngine.Random.value < 0.35f)
                TryUpgradeTurret(false, broadcast: false);
            if (Opponent.specialCooldown <= 0f && CountUnits(true) >= 3)
                TryTriggerSpecial(false, broadcast: false);

            QuizUnitType pick = Opponent.bioPoints >= 85f && UnityEngine.Random.value < 0.45f
                ? QuizUnitType.Outbreak
                : (UnityEngine.Random.value < 0.6f ? QuizUnitType.Soldier : QuizUnitType.Nurse);
            TrySpawnUnit(false, pick, broadcast: false);
        }

        private BattleUnitInstance FindClosestEnemyInRange(BattleUnitInstance u)
        {
            BattleUnitInstance best = null;
            float bestDist = u.range;
            for (int i = 0; i < _units.Count; i++)
            {
                var other = _units[i];
                if (other.isSelf == u.isSelf || other.hp <= 0f) continue;
                float d = Mathf.Abs(other.x - u.x);
                if (d <= bestDist) { bestDist = d; best = other; }
            }
            return best;
        }

        private BattleUnitInstance FindInjuredAllyInRange(BattleUnitInstance healer)
        {
            BattleUnitInstance best = null;
            float lowestRatio = 0.92f;
            for (int i = 0; i < _units.Count; i++)
            {
                var ally = _units[i];
                if (ally.isSelf != healer.isSelf || ally == healer || ally.hp <= 0f) continue;
                if (Mathf.Abs(ally.x - healer.x) > healer.range) continue;
                float ratio = ally.hp / ally.maxHp;
                if (ratio < lowestRatio) { lowestRatio = ratio; best = ally; }
            }
            return best;
        }

        private int CountUnits(bool isSelf)
        {
            int c = 0;
            for (int i = 0; i < _units.Count; i++)
                if (_units[i].isSelf == isSelf) c++;
            return c;
        }

        private async Task EndMatchAsync()
        {
            if (!IsMatchActive) return;
            IsMatchActive = false;
            _currentQuestion = null;
            if (questionPopup != null) questionPopup.SetActive(false);

            float selfRatio = Self.hp / Self.maxHp;
            float oppRatio = Opponent.hp / Opponent.maxHp;
            bool draw = Mathf.Approximately(selfRatio, oppRatio);
            bool won = selfRatio > oppRatio;

            SetView(setup: false, battle: false, result: true);
            OnSfxRequested?.Invoke(won ? QuizBattleSfx.Victory : QuizBattleSfx.Defeat);
            if (txtResultTitle != null) txtResultTitle.text = draw ? "DRAW" : (won ? "VICTORY" : "DEFEAT");
            if (txtResultSummary != null)
            {
                txtResultSummary.text =
                    $"Base HP: {Mathf.CeilToInt(Self.hp)}/{Self.maxHp:0} vs {Mathf.CeilToInt(Opponent.hp)}/{Opponent.maxHp:0}\n" +
                    $"Reached: {QuizBattleRules.GetAgeName(Self.age)}\n" +
                    $"Quiz Accuracy: {Self.correctCount}/{Self.correctCount + Self.wrongCount}";
            }

            if (ApiManager.Instance != null && _answeredQuestions.Count > 0 && _session != null)
            {
                await ApiManager.Instance.SubmitQuizAsync(
                    _session.sessionId,
                    _answeredQuestions.ToArray(),
                    _selectedAnswers.ToArray());
            }
        }

        private void ShowSetupView()
        {
            IsMatchActive = false;
            _currentQuestion = null;
            _units.Clear();
            SetView(setup: true, battle: false, result: false);
            SetStatus("Choose Bot difficulty or 1v1 PvP.");
        }

        public void SetSetupViewVisible(bool visible)
        {
            if (setupView != null) setupView.SetActive(visible);
        }

        private void SetView(bool setup, bool battle, bool result)
        {
            if (setupView != null) setupView.SetActive(setup);
            if (battleView != null) battleView.SetActive(battle);
            if (resultView != null) resultView.SetActive(result);
        }

        private void RefreshBattleUI()
        {
            if (txtMatchTimer != null)
            {
                int t = Mathf.CeilToInt(_matchTimer);
                txtMatchTimer.text = $"{t / 60:00}:{t % 60:00}";
            }

            if (txtSelfStats != null)
            {
                string queueInfo = _selfQueue.Count > 0
                    ? $"  |  TRAIN: {QuizBattleRules.GetUnit(_selfQueue.Peek()).Label} {_selfTrainTimer:0.0}s ({_selfQueue.Count}/{QuizBattleRules.MaxTrainingQueue})"
                    : string.Empty;
                txtSelfStats.text = $"YOU ({QuizBattleRules.GetAgeName(Self.age)})  |  HP {Mathf.CeilToInt(Self.hp)}/{Self.maxHp:0}  |  {Self.BioPointsInt} BP  |  {Self.xp} XP{queueInfo}";
            }
            if (txtOpponentStats != null)
                txtOpponentStats.text = $"{(IsPvpMode ? "RIVAL" : "BOT")} (LV.{Opponent.age})  |  HP {Mathf.CeilToInt(Opponent.hp)}/{Opponent.maxHp:0}";

            SetBarFill(imgSelfHpFill, Mathf.Clamp01(Self.hp / Self.maxHp), rightToLeft: false);
            SetBarFill(imgOpponentHpFill, Mathf.Clamp01(Opponent.hp / Opponent.maxHp), rightToLeft: true);

            int selfNeedXp = QuizBattleRules.GetEvolveXpCost(Self.age);
            SetBarFill(imgSelfXpFill, Self.age >= 3 ? 1f : Mathf.Clamp01(Self.xp / (float)selfNeedXp), rightToLeft: false);
            int oppNeedXp = QuizBattleRules.GetEvolveXpCost(Opponent.age);
            SetBarFill(imgOpponentXpFill, Opponent.age >= 3 ? 1f : Mathf.Clamp01(Opponent.xp / (float)oppNeedXp), rightToLeft: true);

            bool canQueue = _selfQueue.Count < QuizBattleRules.MaxTrainingQueue
                && (CountUnits(true) + _selfQueue.Count) < QuizBattleRules.MaxUnitsPerSide;
            SetInteractable(btnSpawnNurse, canQueue && Self.bioPoints >= QuizBattleRules.GetUnit(QuizUnitType.Nurse).Cost);
            SetInteractable(btnSpawnSoldier, canQueue && Self.bioPoints >= QuizBattleRules.GetUnit(QuizUnitType.Soldier).Cost);
            SetInteractable(btnSpawnOutbreak, canQueue && Self.bioPoints >= QuizBattleRules.GetUnit(QuizUnitType.Outbreak).Cost);

            int turretCost = QuizBattleRules.GetTurretUpgradeCost(Self.turretLevel);
            bool canTurret = Self.turretLevel < Self.age && Self.bioPoints >= turretCost;
            SetInteractable(btnUpgradeTurret, canTurret);
            if (txtTurretBtn != null)
                txtTurretBtn.text = Self.turretLevel >= 3 ? "TURRET MAX" : $"TURRET LV.{Self.turretLevel + 1}\n{turretCost} BP";

            bool canEvolve = Self.age < 3 && Self.xp >= selfNeedXp;
            SetInteractable(btnEvolveAge, canEvolve);
            if (txtEvolveBtn != null)
                txtEvolveBtn.text = Self.age >= 3 ? "LEVEL 3 MAX" : $"LEVEL UP {Self.age + 1}\n{Self.xp}/{selfNeedXp} XP";

            bool canSpecial = Self.specialCooldown <= 0f;
            SetInteractable(btnSpecial, canSpecial);
            if (txtSpecialBtn != null)
                txtSpecialBtn.text = canSpecial ? "BIO-SANITIZE\nREADY" : $"BIO-SANITIZE\n{Mathf.CeilToInt(Self.specialCooldown)}s";
        }

        private static void SetBarFill(Image fill, float ratio, bool rightToLeft)
        {
            if (fill == null) return;
            var rt = fill.rectTransform;
            rt.anchorMin = new Vector2(rightToLeft ? 1f - ratio : 0f, 0f);
            rt.anchorMax = new Vector2(rightToLeft ? 1f : ratio, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void SetStatus(string msg) { if (txtStatus != null) txtStatus.text = msg; }
        private static void SetInteractable(Button btn, bool on) { if (btn != null) btn.interactable = on; }
        private static void Bind(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }
    }
}
