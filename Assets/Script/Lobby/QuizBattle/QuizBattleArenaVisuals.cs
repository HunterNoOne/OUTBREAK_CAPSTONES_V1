using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby.QuizBattle
{
    /// <summary>
    /// Renders the 70% Age of War 2D Battlefield with animated sprite sheets:
    /// - 3 distinct Falling Question Cards (Easy / Medium / Hard)
    /// - 4-frame Walk & Attack animations for Soldier, Outbreak (and Nurse when added)
    /// - Self Medical Base & Enemy Outbreak Fortress with Gate Open animation on unit spawn
    /// </summary>
    public class QuizBattleArenaVisuals : MonoBehaviour
    {
        [Header("Core References (Assign in Inspector)")]
        [SerializeField] private QuizBattleController controller;
        [SerializeField] private RectTransform skyDropZone;
        [SerializeField] private RectTransform groundLane;
        [SerializeField] private Image imgSelfBase;
        [SerializeField] private Image imgOpponentBase;
        [SerializeField] private GameObject selfTurretIcon;
        [SerializeField] private GameObject opponentTurretIcon;
        [SerializeField] private Image specialFlashOverlay;
        [SerializeField] private TMP_FontAsset cardFont;
        [SerializeField] private GameObject customUnitPrefab;

        [Header("Card Sprites")]
        [SerializeField] private Sprite sprCardEasy;
        [SerializeField] private Sprite sprCardMedium;
        [SerializeField] private Sprite sprCardHard;

        [Header("Base Sprites")]
        [SerializeField] private Sprite sprBaseSelfClosed;
        [SerializeField] private Sprite sprBaseSelfOpen;
        [SerializeField] private Sprite sprBaseEnemyClosed;
        [SerializeField] private Sprite sprBaseEnemyOpen;

        [Header("Unit Animation Frames")]
        [SerializeField] private Sprite[] nurseWalkFrames;
        [SerializeField] private Sprite[] nurseAttackFrames;
        [SerializeField] private Sprite[] soldierWalkFrames;
        [SerializeField] private Sprite[] soldierAttackFrames;
        [SerializeField] private Sprite[] outbreakWalkFrames;
        [SerializeField] private Sprite[] outbreakAttackFrames;
        [SerializeField] private Sprite[] turretIdleFrames;
        [SerializeField] private Sprite[] turretFireFrames;

        [Header("Tuning")]
        [SerializeField] private float cardSpawnInterval = 3.2f;
        [SerializeField] private int maxFallingCards = 4;
        [SerializeField] private float animFps = 5.5f;
        [SerializeField] private float gateOpenSeconds = 0.65f;

        private sealed class FallingCard
        {
            public RectTransform Rect;
            public QuizCardDifficulty Difficulty;
            public float Speed;
        }

        private sealed class UnitView
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Body;
            public Image HpFill;
        }

        private readonly List<FallingCard> _fallingCards = new List<FallingCard>();
        private readonly Dictionary<int, UnitView> _unitViews = new Dictionary<int, UnitView>();
        private readonly HashSet<int> _seenIds = new HashSet<int>();

        private float _spawnTimer;
        private float _specialFlashTimer;
        private float _selfGateTimer;
        private float _enemyGateTimer;
        private float _selfTurretFireTimer;
        private float _enemyTurretFireTimer;
        private Image _imgSelfTurret;
        private Image _imgOppTurret;
        private GameObject _trainBarRoot;
        private RectTransform _trainBarFill;
        private TMP_Text _trainBarText;

        private void Awake()
        {
            if (imgSelfBase != null) { imgSelfBase.preserveAspect = true; imgSelfBase.color = Color.white; }
            if (imgOpponentBase != null) { imgOpponentBase.preserveAspect = true; imgOpponentBase.color = Color.white; }
            if (selfTurretIcon != null)
            {
                _imgSelfTurret = selfTurretIcon.GetComponent<Image>();
                if (_imgSelfTurret != null) { _imgSelfTurret.preserveAspect = true; _imgSelfTurret.color = Color.white; }
            }
            if (opponentTurretIcon != null)
            {
                _imgOppTurret = opponentTurretIcon.GetComponent<Image>();
                if (_imgOppTurret != null) { _imgOppTurret.preserveAspect = true; _imgOppTurret.color = Color.white; }
                opponentTurretIcon.transform.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        private void OnEnable()
        {
            if (controller != null)
            {
                controller.OnSpecialVisualTriggered -= HandleSpecialFlash;
                controller.OnSpecialVisualTriggered += HandleSpecialFlash;
                controller.OnTurretFired -= HandleTurretFired;
                controller.OnTurretFired += HandleTurretFired;
            }
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.OnSpecialVisualTriggered -= HandleSpecialFlash;
                controller.OnTurretFired -= HandleTurretFired;
            }
            ClearAll();
        }

        private void Update()
        {
            if (controller == null || !controller.IsMatchActive)
            {
                if (_fallingCards.Count > 0 || _unitViews.Count > 0) ClearAll();
                if (_trainBarRoot != null) _trainBarRoot.SetActive(false);
                return;
            }

            float dt = Time.deltaTime;
            TickFallingCards(dt);
            UpdateTrainingCountdownBar();
            SyncUnitViews();
            SyncBaseVisuals(dt);
        }

        private void HandleSpecialFlash(bool isSelf)
        {
            _specialFlashTimer = 0.45f;
            if (specialFlashOverlay != null)
            {
                specialFlashOverlay.gameObject.SetActive(true);
                specialFlashOverlay.color = isSelf ? new Color(0f, 0.95f, 1f, 0.35f) : new Color(1f, 0.2f, 0.3f, 0.35f);
            }
        }

        private void HandleTurretFired(bool isSelf)
        {
            if (isSelf) _selfTurretFireTimer = 0.55f;
            else _enemyTurretFireTimer = 0.55f;
        }

        private void SyncBaseVisuals(float dt)
        {
            _selfGateTimer = Mathf.Max(0f, _selfGateTimer - dt);
            _enemyGateTimer = Mathf.Max(0f, _enemyGateTimer - dt);
            _selfTurretFireTimer = Mathf.Max(0f, _selfTurretFireTimer - dt);
            _enemyTurretFireTimer = Mathf.Max(0f, _enemyTurretFireTimer - dt);

            if (imgSelfBase != null)
                imgSelfBase.sprite = _selfGateTimer > 0f && sprBaseSelfOpen != null ? sprBaseSelfOpen : sprBaseSelfClosed;
            if (imgOpponentBase != null)
                imgOpponentBase.sprite = _enemyGateTimer > 0f && sprBaseEnemyOpen != null ? sprBaseEnemyOpen : sprBaseEnemyClosed;

            int tFrame = Mathf.FloorToInt(Time.time * animFps) % 4;
            if (selfTurretIcon != null)
            {
                selfTurretIcon.SetActive(controller.Self.turretLevel > 0);
                UpdateTurretSprite(_imgSelfTurret, _selfTurretFireTimer > 0f, tFrame);
            }
            if (opponentTurretIcon != null)
            {
                opponentTurretIcon.SetActive(controller.Opponent.turretLevel > 0);
                UpdateTurretSprite(_imgOppTurret, _enemyTurretFireTimer > 0f, tFrame);
            }

            if (_specialFlashTimer > 0f && specialFlashOverlay != null)
            {
                _specialFlashTimer -= dt;
                if (_specialFlashTimer <= 0f) specialFlashOverlay.gameObject.SetActive(false);
            }
        }

        private void SyncUnitViews()
        {
            if (groundLane == null) return;
            float laneWidth = Mathf.Max(400f, groundLane.rect.width);
            int frameIdx = Mathf.FloorToInt(Time.time * animFps) % 4;

            _seenIds.Clear();
            var units = controller.ActiveUnits;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                _seenIds.Add(u.id);

                if (!_unitViews.TryGetValue(u.id, out var view))
                {
                    view = CreateUnitView(u);
                    _unitViews[u.id] = view;
                    if (u.isSelf) _selfGateTimer = gateOpenSeconds;
                    else _enemyGateTimer = gateOpenSeconds;
                }

                float xPos = u.x * laneWidth;
                view.Rect.anchoredPosition = new Vector2(xPos, -14f);
                float hpRatio = Mathf.Clamp01(u.hp / u.maxHp);
                if (view.HpFill != null) view.HpFill.rectTransform.anchorMax = new Vector2(hpRatio, 1f);

                Sprite animSprite = GetUnitFrame(u.type, u.isEngaged, (frameIdx + u.id) % 4);
                if (view.Body != null)
                {
                    if (animSprite != null) view.Body.sprite = animSprite;
                    view.Body.color = u.hitFlashTimer > 0f
                        ? new Color(1f, 0.35f, 0.35f, 1f)
                        : (u.poisonRemainingSeconds > 0f
                            ? new Color(0.55f, 1f, 0.55f, 1f)
                            : (view.Body.sprite != null ? Color.white : GetFallbackColor(u.type)));
                }
            }

            var toRemove = new List<int>();
            foreach (var kvp in _unitViews)
            {
                if (!_seenIds.Contains(kvp.Key))
                {
                    if (kvp.Value.Root != null) Destroy(kvp.Value.Root);
                    toRemove.Add(kvp.Key);
                }
            }
            for (int i = 0; i < toRemove.Count; i++) _unitViews.Remove(toRemove[i]);
        }

        private UnitView CreateUnitView(BattleUnitInstance u)
        {
            if (customUnitPrefab != null)
            {
                var inst = Instantiate(customUnitPrefab, groundLane);
                inst.name = $"Unit_{u.type}_{u.id}";
                var instRt = inst.GetComponent<RectTransform>();
                var bodyTr = inst.transform.Find("Sprite");
                var body = bodyTr != null ? bodyTr.GetComponent<Image>() : inst.GetComponentInChildren<Image>();
                if (body != null)
                {
                    body.sprite = GetUnitFrame(u.type, false, 0);
                    body.preserveAspect = true;
                    if (!u.isSelf) body.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                }
                var hpTr = inst.transform.Find("HP_Bg/HP_Fill");
                var hp = hpTr != null ? hpTr.GetComponent<Image>() : null;
                return new UnitView { Root = inst, Rect = instRt, Body = body, HpFill = hp };
            }

            var root = new GameObject($"Unit_{u.type}_{u.id}", typeof(RectTransform));
            root.transform.SetParent(groundLane, false);
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(104f, 104f);

            var bodyGo = new GameObject("Sprite", typeof(RectTransform), typeof(Image));
            bodyGo.transform.SetParent(root.transform, false);
            var brt = bodyGo.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = new Vector2(0, -12f);
            if (!u.isSelf) brt.localScale = new Vector3(-1f, 1f, 1f);

            var bodyImg = bodyGo.GetComponent<Image>();
            bodyImg.sprite = GetUnitFrame(u.type, false, 0);
            bodyImg.preserveAspect = true;

            // Mini HP bar above unit
            var hpBg = new GameObject("HP_Bg", typeof(RectTransform), typeof(Image));
            hpBg.transform.SetParent(root.transform, false);
            var hrt = hpBg.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.1f, 1f);
            hrt.anchorMax = new Vector2(0.9f, 1f);
            hrt.offsetMin = new Vector2(0, -8f);
            hrt.offsetMax = Vector2.zero;
            hpBg.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.14f, 0.9f);

            var hpFillGo = new GameObject("HP_Fill", typeof(RectTransform), typeof(Image));
            hpFillGo.transform.SetParent(hpBg.transform, false);
            var frt = hpFillGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            var hpFill = hpFillGo.GetComponent<Image>();
            hpFill.color = u.isSelf ? new Color(0.18f, 0.96f, 0.55f) : new Color(1f, 0.3f, 0.35f);
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.fillAmount = 1f;

            return new UnitView { Root = root, Rect = rt, Body = bodyImg, HpFill = hpFill };
        }

        private void TickFallingCards(float dt)
        {
            if (skyDropZone == null) return;

            if (controller.CanPickQuestion)
            {
                _spawnTimer -= dt;
                if (_spawnTimer <= 0f && _fallingCards.Count < maxFallingCards)
                {
                    SpawnFallingCard();
                    _spawnTimer = cardSpawnInterval;
                }
            }

            float bottomY = -skyDropZone.rect.height * 0.5f - 60f;
            for (int i = _fallingCards.Count - 1; i >= 0; i--)
            {
                var c = _fallingCards[i];
                if (c.Rect == null) { _fallingCards.RemoveAt(i); continue; }

                Vector2 pos = c.Rect.anchoredPosition;
                pos.y -= c.Speed * dt;
                c.Rect.anchoredPosition = pos;

                if (pos.y < bottomY)
                {
                    Destroy(c.Rect.gameObject);
                    _fallingCards.RemoveAt(i);
                }
            }
        }

        private void SpawnFallingCard()
        {
            QuizCardDifficulty diff = (QuizCardDifficulty)Random.Range(0, 3);
            var go = new GameObject($"FallingCard_{diff}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(skyDropZone, false);

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(118f, 136f);
            float halfW = Mathf.Max(120f, skyDropZone.rect.width * 0.5f - 180f);
            float topY = skyDropZone.rect.height * 0.5f + 50f;
            rt.anchoredPosition = new Vector2(Random.Range(-halfW, halfW), topY);

            var img = go.GetComponent<Image>();
            img.sprite = GetCardSprite(diff);
            img.preserveAspect = true;
            img.color = img.sprite != null ? Color.white : GetFallbackCardColor(diff);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(go.transform, false);
            var lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(6f, 4f);
            lrt.offsetMax = new Vector2(-6f, -6f);

            var txt = lblGo.GetComponent<TextMeshProUGUI>();
            if (cardFont != null) txt.font = cardFont;
            txt.alignment = TextAlignmentOptions.Bottom;
            txt.fontSize = 13f;
            txt.fontStyle = FontStyles.Bold;
            txt.color = Color.white;
            var (bp, xp) = QuizBattleRules.GetQuizReward(diff, 10f, 1);
            txt.text = $"+{bp}BP +{xp}XP";

            var entry = new FallingCard
            {
                Rect = rt,
                Difficulty = diff,
                Speed = diff == QuizCardDifficulty.Hard ? 80f : (diff == QuizCardDifficulty.Medium ? 60f : 45f)
            };

            go.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (controller != null && controller.CanPickQuestion)
                {
                    controller.PickDifficulty(entry.Difficulty);
                    _fallingCards.Remove(entry);
                    if (entry.Rect != null) Destroy(entry.Rect.gameObject);
                }
            });

            _fallingCards.Add(entry);
        }

        private void UpdateTrainingCountdownBar()
        {
            if (skyDropZone == null) return;
            int count = controller.SelfTrainingCount;
            if (count <= 0)
            {
                if (_trainBarRoot != null && _trainBarRoot.activeSelf) _trainBarRoot.SetActive(false);
                return;
            }

            if (_trainBarRoot == null) CreateTrainingBar();
            if (!_trainBarRoot.activeSelf) _trainBarRoot.SetActive(true);

            float progress = controller.SelfTrainingProgress;
            if (_trainBarFill != null) _trainBarFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);

            if (_trainBarText != null)
            {
                string unitName = QuizBattleRules.GetUnit(controller.SelfTrainingType).Label;
                _trainBarText.text = $"TRAIN {unitName}  {controller.SelfTrainingRemaining:0.0}s  [{count}/{QuizBattleRules.MaxTrainingQueue}]";
            }
        }

        private void CreateTrainingBar()
        {
            _trainBarRoot = new GameObject("TrainingQueueBar", typeof(RectTransform), typeof(Image));
            _trainBarRoot.transform.SetParent(skyDropZone, false);
            var rootRt = _trainBarRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0f, 1f);
            rootRt.anchorMax = new Vector2(0f, 1f);
            rootRt.pivot = new Vector2(0f, 1f);
            rootRt.anchoredPosition = new Vector2(18f, -14f);
            rootRt.sizeDelta = new Vector2(270f, 38f);
            _trainBarRoot.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.14f, 0.90f);

            var trackGo = new GameObject("Track", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(_trainBarRoot.transform, false);
            var trackRt = trackGo.GetComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0.03f, 0.12f);
            trackRt.anchorMax = new Vector2(0.97f, 0.34f);
            trackRt.offsetMin = Vector2.zero;
            trackRt.offsetMax = Vector2.zero;
            trackGo.GetComponent<Image>().color = new Color(0.15f, 0.2f, 0.28f, 1f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(trackGo.transform, false);
            _trainBarFill = fillGo.GetComponent<RectTransform>();
            _trainBarFill.anchorMin = Vector2.zero;
            _trainBarFill.anchorMax = new Vector2(0f, 1f);
            _trainBarFill.offsetMin = Vector2.zero;
            _trainBarFill.offsetMax = Vector2.zero;
            fillGo.GetComponent<Image>().color = new Color(0f, 0.92f, 1f, 1f);

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(_trainBarRoot.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0.04f, 0.36f);
            txtRt.anchorMax = new Vector2(0.96f, 0.95f);
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;
            _trainBarText = txtGo.GetComponent<TextMeshProUGUI>();
            _trainBarText.fontSize = 14f;
            _trainBarText.fontStyle = FontStyles.Bold;
            _trainBarText.alignment = TextAlignmentOptions.MidlineLeft;
            _trainBarText.color = Color.white;
            _trainBarText.raycastTarget = false;
        }

        private void ClearAll()
        {
            for (int i = 0; i < _fallingCards.Count; i++)
                if (_fallingCards[i].Rect != null) Destroy(_fallingCards[i].Rect.gameObject);
            _fallingCards.Clear();

            foreach (var kvp in _unitViews)
                if (kvp.Value.Root != null) Destroy(kvp.Value.Root);
            _unitViews.Clear();
        }

        private void UpdateTurretSprite(Image img, bool isFiring, int frame)
        {
            if (img == null) return;
            Sprite[] frames = isFiring ? turretFireFrames : turretIdleFrames;
            if (frames != null && frames.Length > 0)
            {
                Sprite s = frames[frame % frames.Length] ?? frames[0];
                if (s != null) img.sprite = s;
            }
        }

        private Sprite GetUnitFrame(QuizUnitType type, bool isAttacking, int frame)
        {
            Sprite[] frames = type switch
            {
                QuizUnitType.Nurse => isAttacking ? nurseAttackFrames : nurseWalkFrames,
                QuizUnitType.Soldier => isAttacking ? soldierAttackFrames : soldierWalkFrames,
                _ => isAttacking ? outbreakAttackFrames : outbreakWalkFrames
            };
            if (frames == null || frames.Length == 0) return null;
            return frames[frame % frames.Length] ?? frames[0];
        }

        private Sprite GetCardSprite(QuizCardDifficulty d) => d switch
        {
            QuizCardDifficulty.Hard => sprCardHard,
            QuizCardDifficulty.Medium => sprCardMedium,
            _ => sprCardEasy
        };

        private static Color GetFallbackCardColor(QuizCardDifficulty d) => d switch
        {
            QuizCardDifficulty.Hard => new Color(1f, 0.42f, 0.25f),
            QuizCardDifficulty.Medium => new Color(1f, 0.8f, 0.2f),
            _ => new Color(0.25f, 0.95f, 0.55f)
        };

        private static Color GetFallbackColor(QuizUnitType type) => type switch
        {
            QuizUnitType.Nurse => new Color(0.2f, 0.95f, 0.65f),
            QuizUnitType.Soldier => new Color(0.2f, 0.75f, 1f),
            _ => new Color(1f, 0.25f, 0.3f)
        };

#if UNITY_EDITOR
        [ContextMenu("Auto-Fill Sprites (1-Click)")]
        private void AutoFillSpritesInEditor()
        {
            UnityEditor.Undo.RecordObject(this, "Auto-Fill QuizBattle Sprites");
            if (controller == null) controller = GetComponent<QuizBattleController>();

            sprCardEasy = Resources.Load<Sprite>("UI/QuizBattle/spr_card_easy");
            sprCardMedium = Resources.Load<Sprite>("UI/QuizBattle/spr_card_medium");
            sprCardHard = Resources.Load<Sprite>("UI/QuizBattle/spr_card_hard");

            sprBaseSelfClosed = Resources.Load<Sprite>("UI/QuizBattle/spr_base_self_closed");
            sprBaseSelfOpen = Resources.Load<Sprite>("UI/QuizBattle/spr_base_self_open");
            sprBaseEnemyClosed = Resources.Load<Sprite>("UI/QuizBattle/spr_base_enemy_closed");
            sprBaseEnemyOpen = Resources.Load<Sprite>("UI/QuizBattle/spr_base_enemy_open");

            nurseWalkFrames = LoadEditorFrames("UI/QuizBattle/spr_unit_nurse_walk_", 4);
            nurseAttackFrames = LoadEditorFrames("UI/QuizBattle/spr_unit_nurse_atk_", 4);
            soldierWalkFrames = LoadEditorFrames("UI/QuizBattle/spr_unit_soldier_walk_", 4);
            soldierAttackFrames = LoadEditorFrames("UI/QuizBattle/spr_unit_soldier_atk_", 4);
            outbreakWalkFrames = LoadEditorFrames("UI/QuizBattle/spr_unit_outbreak_walk_", 4);
            outbreakAttackFrames = LoadEditorFrames("UI/QuizBattle/spr_unit_outbreak_atk_", 4);
            turretIdleFrames = LoadEditorFrames("UI/QuizBattle/spr_turret_idle_", 4);
            turretFireFrames = LoadEditorFrames("UI/QuizBattle/spr_turret_fire_", 4);

            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log("[QuizBattleArenaVisuals] Filled all 39 sprites (including Turret) into Inspector!");
        }

        private static Sprite[] LoadEditorFrames(string prefix, int count)
        {
            var arr = new Sprite[count];
            for (int i = 0; i < count; i++) arr[i] = Resources.Load<Sprite>($"{prefix}{i}");
            return arr;
        }
#endif
    }
}
