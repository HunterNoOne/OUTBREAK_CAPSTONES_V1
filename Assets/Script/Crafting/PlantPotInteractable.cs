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

        [Header("Visuals")]
        [SerializeField] private GameObject seedVisual;
        [SerializeField] private GameObject sproutVisual;
        [SerializeField] private GameObject youngVisual;
        [SerializeField] private GameObject matureVisual;

        [Networked] private NetworkBool Planted { get; set; }
        [Networked] private float GrownSeconds { get; set; }

        private bool _localPlanted;
        private float _localGrown;

        private Text _timelineTitle;
        private Text _timelineTime;
        private Image _timelineFill;
        private Transform _timelineRoot;

        private void Awake()
        {
            interactionType = InteractType.Instant;
            promptMessage = "Chậu cây";
            maxInteractionDistance = 2.5f;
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
                return Count(player, SeedItemId) > 0;
            return stage == PlantStage.Mature && Count(player, SampleItemId) >= 0
                && player.Inventory != null && player.Inventory.CanAddItem(SampleItemId, 1);
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (!CanGarden(player)) return string.Empty;

            switch (CurrentStage())
            {
                case PlantStage.Empty:
                    return Count(player, SeedItemId) > 0
                        ? "[E] Trồng hạt giống"
                        : "Cần hạt giống";
                case PlantStage.Seed:
                    return $"Hạt đang nảy mầm  •  {SecondsUntil(sproutAt):0}s";
                case PlantStage.Sprout:
                    return $"Cây non  •  {SecondsUntil(youngAt):0}s";
                case PlantStage.Young:
                    return $"Đang lớn  •  {SecondsUntil(matureAt):0}s";
                default:
                    return player.Inventory != null && player.Inventory.CanAddItem(SampleItemId, 1)
                        ? "[E] Thu hoạch mẫu cây"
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
            if (!player.Inventory.RemoveItemById(SeedItemId, 1)) return;
            ConsumeNearbySeedBags();
            Planted = true;
            GrownSeconds = 0f;
        }

        private void Harvest(PlayerController player)
        {
            if (!player.Inventory.AddItem(SampleItemId, 1)) return;
            Planted = false;
            GrownSeconds = 0f;
        }

        private void PlantLocal(PlayerController player)
        {
            if (player.Inventory == null || !player.Inventory.RemoveItemById(SeedItemId, 1)) return;
            ConsumeNearbySeedBags();
            _localPlanted = true;
            _localGrown = 0f;
        }

        private void HarvestLocal(PlayerController player)
        {
            if (player.Inventory == null || !player.Inventory.AddItem(SampleItemId, 1)) return;
            _localPlanted = false;
            _localGrown = 0f;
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
            if (sproutVisual != null) sproutVisual.SetActive(stage == PlantStage.Sprout);
            if (youngVisual != null) youngVisual.SetActive(stage == PlantStage.Young);
            if (matureVisual != null) matureVisual.SetActive(stage == PlantStage.Mature);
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
                    PlantStage.Seed => "HẠT GIỐNG",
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

        private void ConsumeNearbySeedBags()
        {
            ItemPickupInteractable[] pickups = FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None);
            foreach (ItemPickupInteractable pickup in pickups)
            {
                if (pickup == null) continue;
                bool seedBag = pickup.name.Contains("Seed") || pickup.name.Contains("Hạt") || pickup.name.Contains("Hat");
                if (!seedBag) continue;
                if (Vector3.Distance(pickup.transform.position, transform.position) > 6f)
                    continue;
                if (pickup.Object != null && pickup.Object.IsValid && Runner != null && HasStateAuthority)
                    Runner.Despawn(pickup.Object);
                else
                    Destroy(pickup.gameObject);
            }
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
