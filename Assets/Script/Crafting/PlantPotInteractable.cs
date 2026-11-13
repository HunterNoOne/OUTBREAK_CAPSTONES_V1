using System.Collections.Generic;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;
using OUTBREAK.Game;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Crafting
{
    /// <summary>
    /// Một chậu mẫu: trồng hạt, lớn theo thời gian, thu hoạch mẫu cây để chế vaccine.
    /// </summary>
    public sealed class PlantPotInteractable : NetworkInteractableObject
    {
        public const string SeedItemId = "item_seed";
        public const string SampleItemId = "item_plant_sample";

        [Header("Timeline (giây, cộng dồn từ lúc gieo)")]
        [SerializeField] private float sproutAt = 10f;
        [SerializeField] private float youngAt = 25f;
        [SerializeField] private float matureAt = 45f;

        [Header("Cây thu hoạch")]
        [SerializeField] private int cropIndex;
        [SerializeField] private string harvestItemId = "item_plant_mint";
        [SerializeField] private string cropName = "Bạc hà";
        [SerializeField] private GameObject seedVisual;
        [SerializeField] private GameObject sproutVisual;
        [SerializeField] private GameObject youngVisual;
        [SerializeField] private GameObject matureVisual;

        [Networked] private NetworkBool Planted { get; set; }
        [Networked] private float GrownSeconds { get; set; }

        [Networked] private int CropKind { get; set; }

        private bool _localPlanted;
        private float _localGrown;
        private int _localKind;
        private readonly Dictionary<string, GameObject> _cropStages = new Dictionary<string, GameObject>();

        private Text _timelineTitle;
        private Text _timelineTime;
        private Image _timelineFill;
        private Transform _timelineRoot;

        private void Awake()
        {
            interactionType = InteractType.Instant;
            promptMessage = "Chậu cây";
            maxInteractionDistance = 2.5f;
            ResolveCrop();
            ResolveVisuals();
            EnsureTimeline();
            ShowStage(PlantStage.Empty);
        }

        public override void Spawned()
        {
            ShowStage(CurrentStage());
        }

        private void OnDestroy()
        {
            if (Alive(_timelineRoot))
                Destroy(_timelineRoot.gameObject);
            ForgetTimeline();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !Planted || GrownSeconds >= matureAt) return;
            GrownSeconds += Runner.DeltaTime;
        }

        public override void Render()
        {
            if (Object == null || !Object.IsValid) return;
            ResolveCrop();
            ShowStage(CurrentStage());
            UpdateTimeline();
        }

        private void Update()
        {
            if (this == null) return;
            if (Object != null && Object.IsValid) return;
            if (_localPlanted && _localGrown < matureAt)
                _localGrown += Time.deltaTime;
            ShowStage(StageFrom(_localPlanted, _localGrown));
            UpdateTimeline();
        }

        public override bool CanInteract(PlayerController player)
        {
            if (!CanGarden(player)) return false;
            if (Vector3.Distance(transform.position, player.transform.position) > maxInteractionDistance)
                return false;

            PlantStage stage = CurrentStage();
            if (stage == PlantStage.Empty)
                return FindCarriedSeed(player) >= 0;
            return stage == PlantStage.Mature
                && player.Inventory != null && player.Inventory.CanAddItem(harvestItemId, 1);
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (!CanGarden(player)) return string.Empty;

            switch (CurrentStage())
            {
                case PlantStage.Empty:
                    int carried = FindCarriedSeed(player);
                    return carried >= 0
                        ? $"[E] Trồng {SeedName(carried)}"
                        : "Cần hạt bạc hà, nha đam hoặc thảo dược";
                case PlantStage.Seed:
                    return $"Hạt đang nảy mầm  •  {SecondsUntil(sproutAt):0}s";
                case PlantStage.Sprout:
                    return $"Cây non  •  {SecondsUntil(youngAt):0}s";
                case PlantStage.Young:
                    return $"Đang lớn  •  {SecondsUntil(matureAt):0}s";
                default:
                    return player.Inventory != null && player.Inventory.CanAddItem(harvestItemId, 1)
                        ? $"[E] Thu hoạch {cropName}"
                        : "Túi đồ đầy, không thu hoạch được";
            }
        }

        public override void OnInteract(PlayerController player)
        {
            if (!CanInteract(player)) return;

            if (Object != null && Object.IsValid)
            {
                if (!HasStateAuthority) return;
                if (CurrentStage() == PlantStage.Empty) Plant(player);
                else Harvest(player);
                return;
            }

            if (StageFrom(_localPlanted, _localGrown) == PlantStage.Empty) PlantLocal(player);
            else HarvestLocal(player);
        }

        private void Plant(PlayerController player)
        {
            int kind = FindCarriedSeed(player);
            if (kind < 0 || !player.Inventory.RemoveItemById(CarriedSeedId(player, kind), 1)) return;
            CropKind = kind;
            ApplyCrop(kind);
            Planted = true;
            GrownSeconds = 0f;
        }

        private void Harvest(PlayerController player)
        {
            if (!player.Inventory.AddItem(harvestItemId, 1)) return;
            SelectHarvested(player, harvestItemId);
            Planted = false;
            GrownSeconds = 0f;
        }

        private void PlantLocal(PlayerController player)
        {
            int kind = FindCarriedSeed(player);
            if (kind < 0 || player.Inventory == null || !player.Inventory.RemoveItemById(CarriedSeedId(player, kind), 1)) return;
            ApplyCrop(kind);
            _localKind = kind;
            _localPlanted = true;
            _localGrown = 0f;
        }

        private void HarvestLocal(PlayerController player)
        {
            if (player.Inventory == null || !player.Inventory.AddItem(harvestItemId, 1)) return;
            SelectHarvested(player, harvestItemId);
            _localPlanted = false;
            _localGrown = 0f;
        }

        private static void SelectHarvested(PlayerController player, string itemId)
        {
            InventoryManager inventory = player != null ? player.Inventory : null;
            if (inventory == null || !inventory.HasStateAuthority) return;
            for (int i = 0; i < InventoryManager.TOOLBAR_SIZE; i++)
            {
                InventoryItem item = inventory.Items[i];
                if (!item.IsEmpty && string.Equals(item.ItemId.ToString(), itemId, System.StringComparison.OrdinalIgnoreCase))
                {
                    inventory.SelectedSlotIndex = i;
                    return;
                }
            }
        }

        private PlantStage CurrentStage()
        {
            if (Object != null && Object.IsValid)
                return StageFrom(Planted, GrownSeconds);
            return StageFrom(_localPlanted, _localGrown);
        }

        private PlantStage StageFrom(bool planted, float grown)
        {
            if (!planted) return PlantStage.Empty;
            if (grown >= matureAt) return PlantStage.Mature;
            if (grown >= youngAt) return PlantStage.Young;
            if (grown >= sproutAt) return PlantStage.Sprout;
            return PlantStage.Seed;
        }

        private float SecondsUntil(float mark)
        {
            float grown = Object != null && Object.IsValid ? GrownSeconds : _localGrown;
            return Mathf.Max(0f, mark - grown);
        }

        private void ShowStage(PlantStage stage)
        {
            if (stage != PlantStage.Empty) HideSeedBag();
            int kind = CurrentKind();
            bool useShared = !HasCropStages(kind);
            if (sproutVisual != null) sproutVisual.SetActive(useShared && stage == PlantStage.Sprout);
            if (youngVisual != null) youngVisual.SetActive(useShared && stage == PlantStage.Young);
            if (matureVisual != null) matureVisual.SetActive(useShared && stage == PlantStage.Mature);
            ShowCropStage(kind, stage);
        }

        private void HideSeedBag()
        {
            if (seedVisual != null) seedVisual.SetActive(false);
            foreach (Transform child in transform)
            {
                string name = child.name;
                if (name == "Pot" || name.StartsWith("Stage_Sprout") || name.StartsWith("Stage_Young") || name.StartsWith("Stage_Mature"))
                    continue;
                if (name.Contains("Seed") || name.Contains("Bag") || name.Contains("Hat") || name.Contains("Hạt") || name.Contains("Stage_Seed"))
                    child.gameObject.SetActive(false);
            }
        }

        private void EnsureTimeline()
        {
            if (Alive(_timelineRoot)) return;
            ForgetTimeline();
            if (!Alive(this) || !Alive(transform)) return;

            GameObject root = new GameObject("PlantGrowthHUD");
            _timelineRoot = root.transform;

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject panel = CreateUi("Panel", root.transform);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 36f);
            panelRect.sizeDelta = new Vector2(720f, 132f);
            panel.AddComponent<Image>().color = new Color(0.04f, 0.08f, 0.07f, 0.92f);

            _timelineTitle = CreateLabel("Title", panel.transform, 36, FontStyle.Bold, new Color(0.55f, 0.95f, 0.62f));
            RectTransform titleRect = _timelineTitle.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.52f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(20f, 0f);
            titleRect.offsetMax = new Vector2(-20f, -10f);

            GameObject track = CreateUi("Track", panel.transform);
            RectTransform trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0.06f, 0.28f);
            trackRect.anchorMax = new Vector2(0.94f, 0.48f);
            trackRect.offsetMin = Vector2.zero;
            trackRect.offsetMax = Vector2.zero;
            track.AddComponent<Image>().color = new Color(0.1f, 0.14f, 0.12f, 1f);

            GameObject fill = CreateUi("Fill", track.transform);
            _timelineFill = fill.AddComponent<Image>();
            _timelineFill.color = new Color(0.35f, 0.82f, 0.38f, 1f);
            _timelineFill.type = Image.Type.Filled;
            _timelineFill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(fill.GetComponent<RectTransform>());

            _timelineTime = CreateLabel("Time", panel.transform, 26, FontStyle.Normal, Color.white);
            RectTransform timeRect = _timelineTime.rectTransform;
            timeRect.anchorMin = new Vector2(0f, 0f);
            timeRect.anchorMax = new Vector2(1f, 0.26f);
            timeRect.offsetMin = new Vector2(16f, 6f);
            timeRect.offsetMax = new Vector2(-16f, 0f);

            root.SetActive(false);
        }

        private void UpdateTimeline()
        {
            if (!Alive(_timelineRoot))
            {
                ForgetTimeline();
                EnsureTimeline();
            }
            if (!Alive(_timelineRoot)) return;

            PlantStage stage = CurrentStage();
            bool show = stage != PlantStage.Empty && IsLocalGardener();
            _timelineRoot.gameObject.SetActive(show);
            if (!show) return;

            float grown = Object != null && Object.IsValid ? GrownSeconds : _localGrown;
            float progress = matureAt <= 0f ? 1f : Mathf.Clamp01(grown / matureAt);
            if (_timelineFill != null) _timelineFill.fillAmount = progress;

            if (Alive(_timelineTitle))
            {
                _timelineTitle.text = stage switch
                {
                    PlantStage.Seed => cropName.ToUpperInvariant(),
                    PlantStage.Sprout => "NẢY MẦM",
                    PlantStage.Young => "CÂY NON",
                    _ => "THU HOẠCH"
                };
            }

            if (Alive(_timelineTime))
            {
                _timelineTime.text = stage == PlantStage.Mature
                    ? "SẴN SÀNG  •  BẤM E"
                    : $"CÒN {SecondsUntil(matureAt):0} GIÂY";
            }
        }

        private bool IsLocalGardener()
        {
            PlayerState local = PlayerState.FindLocalPlayer();
            return local != null && (local.IsSurvivor || local.IsDCA);
        }

        private void ShowCropStage(int kind, PlantStage stage)
        {
            foreach (GameObject stageObject in _cropStages.Values)
            {
                if (stageObject != null) stageObject.SetActive(false);
            }
            if (stage != PlantStage.Sprout && stage != PlantStage.Young && stage != PlantStage.Mature)
                return;

            string key = kind + "_" + stage;
            if (!_cropStages.TryGetValue(key, out GameObject visual) || visual == null)
            {
                GameObject source = Resources.Load<GameObject>(StageResource(kind, stage));
                if (source == null) return;
                visual = Instantiate(source, transform);
                visual.name = "Crop_" + key;
                visual.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                visual.transform.localRotation = Quaternion.identity;
                float scale = stage == PlantStage.Sprout ? 0.45f : stage == PlantStage.Young ? 0.72f : 1f;
                visual.transform.localScale = Vector3.one * scale;
                _cropStages[key] = visual;
            }
            visual.SetActive(true);
        }

        private static bool HasCropStages(int kind)
        {
            return Resources.Load<GameObject>(StageResource(kind, PlantStage.Mature)) != null;
        }

        private static string StageResource(int kind, PlantStage stage)
        {
            string crop = kind switch
            {
                1 => "Aloe",
                2 => "Herb",
                _ => "Mint"
            };
            string step = stage switch
            {
                PlantStage.Sprout => "Sprout",
                PlantStage.Young => "Young",
                PlantStage.Mature => "Mature",
                _ => null
            };
            return step == null ? null : "Crafting/Stages/" + crop + step;
        }

        private int CurrentKind()
        {
            if (Object != null && Object.IsValid) return Mathf.Clamp(CropKind, 0, 2);
            if (_localPlanted) return Mathf.Clamp(_localKind, 0, 2);
            return Mathf.Clamp(cropIndex, 0, 2);
        }

        private static GameObject CreateUi(string name, Transform parent)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            return item;
        }

        private static Text CreateLabel(string name, Transform parent, int size, FontStyle style, Color color)
        {
            GameObject item = CreateUi(name, parent);
            Text text = item.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void ForgetTimeline()
        {
            _timelineRoot = null;
            _timelineTitle = null;
            _timelineTime = null;
            _timelineFill = null;
        }

        private static bool Alive(Object target)
        {
            return target != null;
        }

        private void ResolveCrop()
        {
            int kind = Object != null && Object.IsValid ? CropKind : cropIndex;
            ApplyCrop(Mathf.Clamp(kind, 0, 2));
        }

        private void ApplyCrop(int kind)
        {
            switch (kind)
            {
                case 1:
                    cropName = "Nha đam";
                    harvestItemId = "item_plant_aloe";
                    sproutAt = 12f;
                    youngAt = 28f;
                    matureAt = 50f;
                    break;
                case 2:
                    cropName = "Thảo dược";
                    harvestItemId = "item_plant_herb";
                    sproutAt = 16f;
                    youngAt = 36f;
                    matureAt = 64f;
                    break;
                default:
                    cropName = "Bạc hà";
                    harvestItemId = "item_plant_mint";
                    sproutAt = 8f;
                    youngAt = 18f;
                    matureAt = 32f;
                    break;
            }
        }

        private static int FindCarriedSeed(PlayerController player)
        {
            if (Count(player, "item_seed_mint") > 0 || Count(player, SeedItemId) > 0) return 0;
            if (Count(player, "item_seed_aloe") > 0) return 1;
            if (Count(player, "item_seed_herb") > 0) return 2;
            return -1;
        }

        private static string SeedId(int kind)
        {
            return kind switch
            {
                1 => "item_seed_aloe",
                2 => "item_seed_herb",
                _ => "item_seed_mint"
            };
        }

        private static string CarriedSeedId(PlayerController player, int kind)
        {
            string specific = SeedId(kind);
            return Count(player, specific) > 0 ? specific : SeedItemId;
        }

        private static string SeedName(int kind)
        {
            return kind switch
            {
                1 => "hạt nha đam",
                2 => "hạt thảo dược",
                _ => "hạt bạc hà"
            };
        }

        private void ResolveVisuals()
        {
            seedVisual ??= FindVisual("Stage_Seed");
            sproutVisual ??= FindVisual("Stage_Sprout");
            youngVisual ??= FindVisual("Stage_Young");
            matureVisual ??= FindVisual("Stage_Mature");
        }

        private GameObject FindVisual(string childName)
        {
            Transform child = transform.Find(childName);
            return child != null ? child.gameObject : null;
        }

        private static bool CanGarden(PlayerController player)
        {
            PlayerState state = player != null ? player.GetComponent<PlayerState>() : null;
            return state != null && (state.IsSurvivor || state.IsDCA) && !state.IsIncapacitated;
        }

        private static int Count(PlayerController player, string itemId)
        {
            return player != null && player.Inventory != null ? player.Inventory.CountItem(itemId) : 0;
        }

        private enum PlantStage
        {
            Empty,
            Seed,
            Sprout,
            Young,
            Mature
        }
    }
}
