using System.Text;
using Outbreak.Interaction;
using Outbreak.Inventory;
using OUTBREAK.Game;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Outbreak.Crafting
{
    public sealed class CraftingUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image recipeIcon;
        [SerializeField] private TMP_Text recipeNameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text ingredientsText;
        [SerializeField] private TMP_Text durationText;
        [SerializeField] private TMP_Text skillPointText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Image progressFill;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private Button craftButton;
        [SerializeField] private Button closeButton;

        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text pageText;
        private int _page;
        private readonly System.Collections.Generic.List<CraftingRecipe> _recipes = new();

        private static int _closedFrame = -1;
        private CraftingStationInteractable _station;
        private PlayerController _player;
        private InventoryManager _inventory;
        private CraftingRecipe _recipe;
        private PlayerCamera _camera;
        private PlayerInteractionDetector _interactionDetector;
        private bool _open;

        public static CraftingUI Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._open;
        public static bool BlocksPause => IsOpen || Time.frameCount == _closedFrame;

        private void Awake()
        {
            Instance = this;
            craftButton.onClick.AddListener(StartCraft);
            closeButton.onClick.AddListener(() => Close(true));
            if (previousButton != null) previousButton.onClick.AddListener(() => ChangePage(-1));
            if (nextButton != null) nextButton.onClick.AddListener(() => ChangePage(1));
            SetVisible(false);
        }

        public static void Open(CraftingStationInteractable station, PlayerController player)
        {
            if (station == null || player == null) return;
            if (Instance == null)
            {
                CraftingUI prefab = Resources.Load<CraftingUI>("UI/CraftingUI");
                if (prefab == null)
                {
                    Debug.LogError("[CraftingUI] Missing Resources/UI/CraftingUI prefab.");
                    return;
                }
                Instantiate(prefab);
            }
            Instance.Show(station, player);
        }

        public static void DeliverResult(CraftingStationInteractable station, CraftingResult result)
        {
            if (Instance == null || Instance._station != station) return;
            Instance.statusText.text = ResultLabel(result);
            Instance.Refresh();
        }

        private void Show(CraftingStationInteractable station, PlayerController player)
        {
            if (_inventory != null) _inventory.OnInventoryChanged -= Refresh;
            _station = station;
            _player = player;
            _inventory = player.Inventory;
            _recipes.Clear();
            if (station.RecipeDatabase != null)
                foreach (var recipe in station.RecipeDatabase.Recipes)
                    if (recipe != null && recipe.stationType == CraftingStationType.Medical) _recipes.Add(recipe);
            _page = Mathf.Clamp(_page, 0, Mathf.Max(0, _recipes.Count - 1));
            _recipe = _recipes.Count > 0 ? _recipes[_page] : null;
            if (_inventory != null) _inventory.OnInventoryChanged += Refresh;
            _open = true;
            SetVisible(true);
            LockPlayerInput(true);
            statusText.text = string.Empty;
            ApplyRecipe();
            Refresh();
        }

        private void Update()
        {
            if (!_open) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close(true);
                return;
            }
            PlayerState state = _player != null ? _player.GetComponent<PlayerState>() : null;
            if (_station == null || _player == null || state == null
                || !state.IsSurvivor || state.IsIncapacitated)
            {
                Close(false);
                return;
            }
            RefreshProgress();
            RefreshCraftButton();
        }

        public void Close(bool requestCancel)
        {
            if (!_open) return;
            if (requestCancel && _station != null && _station.IsCrafter(_player))
                _station.RequestCancel(_player);
            if (_inventory != null) _inventory.OnInventoryChanged -= Refresh;
            _open = false;
            _closedFrame = Time.frameCount;
            SetVisible(false);
            LockPlayerInput(false);
            _station = null;
            _player = null;
            _inventory = null;
            _recipe = null;
        }

        private void StartCraft()
        {
            if (_station == null || _player == null || _recipe == null) return;
            statusText.text = "ĐANG GỬI YÊU CẦU...";
            craftButton.interactable = false;
            if (_player.HasRecipe(_recipe)) _station.RequestCraft(_player, _recipe.recipeId);
            else _station.RequestUnlock(_player, _recipe.recipeId);
        }

        private void ChangePage(int delta)
        {
            if (_recipes.Count == 0 || _station == null || _station.IsCrafting) return;
            _page = (_page + delta + _recipes.Count) % _recipes.Count;
            _recipe = _recipes[_page];
            statusText.text = string.Empty;
            ApplyRecipe(); Refresh();
        }

        private void ApplyRecipe()
        {
            if (_recipe == null)
            {
                recipeNameText.text = "CHƯA CÓ CÔNG THỨC";
                descriptionText.text = string.Empty;
                recipeIcon.enabled = false;
                return;
            }
            recipeNameText.text = _recipe.displayName.ToUpperInvariant();
            descriptionText.text = _recipe.description;
            recipeIcon.sprite = _recipe.icon;
            recipeIcon.enabled = _recipe.icon != null;
            durationText.text = $"{_recipe.craftDuration:0.#} GIÂY";
            skillPointText.gameObject.SetActive(_recipe.skillPointCost > 0);
            skillPointText.text = $"ĐIỂM KỸ NĂNG: {_recipe.skillPointCost}";
        }

        private void Refresh()
        {
            if (!_open || _recipe == null || _inventory == null) return;
            StringBuilder requirements = new StringBuilder();
            foreach (CraftingIngredient ingredient in _recipe.ingredients)
            {
                int owned = _inventory.CountItem(ingredient.itemId);
                ItemData item = _inventory.itemDatabase != null
                    ? _inventory.itemDatabase.GetById(ingredient.itemId)
                    : null;
                string name = item != null ? item.itemName : ingredient.itemId;
                string color = owned >= ingredient.amount ? "#75E7A5" : "#FF7770";
                requirements.Append("<color=").Append(color).Append(">")
                    .Append(owned).Append("/").Append(ingredient.amount).Append("</color>  ")
                    .Append(name).AppendLine();
            }
            ingredientsText.text = requirements.ToString().TrimEnd();
            RefreshProgress();
            RefreshCraftButton();
        }

        private void RefreshProgress()
        {
            bool crafting = _station != null && _station.IsCrafter(_player);
            float progress = crafting ? _station.Progress : 0f;
            progressFill.fillAmount = progress;
            progressFill.rectTransform.localScale = new Vector3(progress, 1f, 1f);
            progressText.text = crafting
                ? $"ĐANG CHẾ TẠO  {Mathf.CeilToInt(_station.RemainingTime)}s"
                : string.Empty;
        }

        private void RefreshCraftButton()
        {
            if (_recipe == null || _inventory == null || _player == null || _station == null)
            {
                craftButton.interactable = false;
                return;
            }
            bool busy = _station.IsCrafting;
            bool unlocked = _player.HasRecipe(_recipe);
            if (pageText != null) pageText.text = $"{_page + 1}/{_recipes.Count}";
            if (previousButton != null) previousButton.interactable = !busy && _recipes.Count > 1;
            if (nextButton != null) nextButton.interactable = !busy && _recipes.Count > 1;
            skillPointText.gameObject.SetActive(true);
            skillPointText.text = $"BẠN CÓ: {_player.SkillPoints} SP";
            recipeIcon.color = unlocked ? Color.white : new Color(0.35f, 0.35f, 0.35f);
            recipeNameText.text = _recipe.displayName.ToUpperInvariant() + (unlocked ? "" : " [KHÓA]");
            if (!unlocked)
            {
                craftButton.interactable = !busy && _player.SkillPoints >= _recipe.unlockCost;
                var unlockLabel = craftButton.GetComponentInChildren<TMP_Text>();
                if (unlockLabel != null) unlockLabel.text = $"MỞ KHÓA — {_recipe.unlockCost} SP";
                return;
            }
            bool materials = HasAllIngredients();
            bool points = _player.SkillPoints >= _recipe.skillPointCost;
            bool fits = materials && _inventory.CanCraft(_recipe);
            craftButton.interactable = !busy && materials && points && fits;
            TMP_Text label = craftButton.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = busy ? "ĐANG CHẾ TẠO"
                : !materials ? "THIẾU NGUYÊN LIỆU"
                : !points ? "THIẾU ĐIỂM"
                : !fits ? "TÚI ĐỒ ĐẦY"
                : "CHẾ TẠO";
        }

        private bool HasAllIngredients()
        {
            foreach (CraftingIngredient ingredient in _recipe.ingredients)
                if (_inventory.CountItem(ingredient.itemId) < ingredient.amount) return false;
            return true;
        }

        private void LockPlayerInput(bool locked)
        {
            if (_player == null) return;
            _camera ??= _player.GetComponent<PlayerCamera>();
            _interactionDetector ??= _player.GetComponent<PlayerInteractionDetector>();
            if (_camera != null) _camera.enabled = !locked;
            if (_interactionDetector != null) _interactionDetector.enabled = !locked;
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;
            if (locked)
            {
                InteractionUI.Instance?.Hide();
                FindFirstObjectByType<Outbreak.UI.InventoryUIManager>()?.CloseBag();
            }
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup == null) return;
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }

        private static CraftingRecipe FirstMedicalRecipe(CraftingRecipeDatabase database)
        {
            if (database == null) return null;
            foreach (CraftingRecipe recipe in database.Recipes)
                if (recipe != null && recipe.stationType == CraftingStationType.Medical) return recipe;
            return null;
        }

        private static string ResultLabel(CraftingResult result) => result switch
        {
            CraftingResult.Unlocked => "ĐÃ MỞ KHÓA RIÊNG — HÃY TÌM NGUYÊN LIỆU TRÊN MAP",
            CraftingResult.RecipeLocked => "BẠN CHƯA MỞ CÔNG THỨC NÀY",
            CraftingResult.LootUnavailable => "MAP CHƯA ĐỦ ĐIỂM NGUYÊN LIỆU — CHƯA TRỪ SP",
            CraftingResult.Started => "ĐANG CHẾ TẠO...",
            CraftingResult.Completed => "CHẾ TẠO THÀNH CÔNG — ĐÃ THÊM VÀO TÚI",
            CraftingResult.Cancelled => "ĐÃ HỦY CHẾ TẠO",
            CraftingResult.MissingIngredients => "NGUYÊN LIỆU ĐÃ THAY ĐỔI",
            CraftingResult.InventoryFull => "KHÔNG ĐỦ CHỖ TRỐNG",
            CraftingResult.StationBusy => "BÀN ĐANG ĐƯỢC SỬ DỤNG",
            CraftingResult.MissingSkillPoints => "KHÔNG ĐỦ ĐIỂM KỸ NĂNG",
            _ => "KHÔNG THỂ CHẾ TẠO"
        };

        private void OnDestroy()
        {
            if (_inventory != null) _inventory.OnInventoryChanged -= Refresh;
            if (_open) LockPlayerInput(false);
            if (Instance == this) Instance = null;
        }
    }
}
