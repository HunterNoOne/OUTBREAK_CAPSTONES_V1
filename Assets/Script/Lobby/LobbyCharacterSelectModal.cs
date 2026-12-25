using System.Collections;
using System.Collections.Generic;
using Outbreak.Game.Workflow;
using Outbreak.Interaction;
using OUTBREAK.Character;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyCharacterSelectModal : MonoBehaviour
    {
        public static LobbyCharacterSelectModal Instance { get; private set; }

        private static readonly Color ColorNeonCyan = new Color(0f, 0.90f, 1f, 1f);
        private static readonly Color ColorEmerald = new Color(0f, 1f, 0.64f, 1f);
        private static readonly Color ColorDarkSurface = new Color(0.027f, 0.082f, 0.125f, 0.92f);
        private static readonly Color ColorLockedRed = new Color(0.85f, 0.25f, 0.30f, 1f);

        [Header("Catalog")]
        [SerializeField] private CharacterCatalog catalog;

        [Header("Header Controls")]
        [SerializeField] private Button btnClose;
        [SerializeField] private TextMeshProUGUI txtCoinBalance;

        [Header("Character Info Panel")]
        [SerializeField] private TextMeshProUGUI txtStatusLine;
        [SerializeField] private TextMeshProUGUI txtCharacterName;
        [SerializeField] private TextMeshProUGUI txtDescription;
        [SerializeField] private Button btnEquip;
        [SerializeField] private TextMeshProUGUI txtEquipLabel;
        [SerializeField] private Image imgEquipBackground;

        [Header("Card List")]
        [SerializeField] private Transform cardContainer;
        [SerializeField] private LobbyCharacterCard cardPrefab;

        [Header("Full-Screen 3D Studio Preview")]
        [SerializeField] private RawImage fullScreenPreviewImage;
        [SerializeField] private Texture studioBackgroundTexture;
        [SerializeField] private CharacterPreviewDragArea previewDragArea;

        [Header("Feedback & Animation")]
        [SerializeField] private CanvasGroup modalCanvasGroup;
        [SerializeField] private TextMeshProUGUI txtToast;

        private readonly List<LobbyCharacterCard> _spawnedCards = new List<LobbyCharacterCard>();
        private readonly List<GameObject> _hiddenLobbyObjects = new List<GameObject>();
        private ICharacterOwnershipProvider _ownershipProvider;
        private CharacterDefinition _selectedDefinition;
        private CharacterPreviewStudio _studio;
        private Coroutine _fadeCoroutine;
        private Coroutine _toastCoroutine;
        private bool _isInitialized;
        private PlayerInputLockScope _inputLockScope;
        private PlayerController _lockedPlayer;
        private string _equippedIdOnOpen;

        private void Awake()
        {
            Instance = this;
            _ownershipProvider = new ShopCharacterOwnershipProvider();
            if (catalog == null)
            {
                catalog = CharacterCatalog.Instance;
            }
            if (modalCanvasGroup == null)
            {
                modalCanvasGroup = GetComponent<CanvasGroup>();
            }
        }

        private void Start()
        {
            if (Application.isPlaying && !_isInitialized)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (btnClose != null)
            {
                btnClose.onClick.RemoveListener(Close);
                btnClose.onClick.AddListener(Close);
            }

            if (btnEquip != null)
            {
                btnEquip.onClick.RemoveListener(HandleEquipClicked);
                btnEquip.onClick.AddListener(HandleEquipClicked);
            }

            EnsureStudio();

            if (previewDragArea != null)
            {
                previewDragArea.BindCallbacks(
                    delta => _studio?.RotateBy(delta),
                    dragging => _studio?.SetDragging(dragging));
            }

            HideUnderlyingLobbyUI();
            InteractionUI.Instance?.Hide();
            AcquireInputLock();

            _equippedIdOnOpen = PlayerProfileManager.GetSelectedCharacterId();
            if (txtToast != null) txtToast.gameObject.SetActive(false);

            RefreshUI();
            PlayFadeIn();
        }

        private void OnDisable()
        {
            if (btnClose != null) btnClose.onClick.RemoveListener(Close);
            if (btnEquip != null) btnEquip.onClick.RemoveListener(HandleEquipClicked);
            if (_studio != null) _studio.Clear();
            RestoreUnderlyingLobbyUI();
            ReleaseInputLock();

            if (Application.isPlaying)
            {
                string currentEquippedId = PlayerProfileManager.GetSelectedCharacterId();
                if (!string.IsNullOrEmpty(currentEquippedId) &&
                    !string.Equals(currentEquippedId, _equippedIdOnOpen, System.StringComparison.OrdinalIgnoreCase))
                {
                    ApplyPendingCharacterSwap(currentEquippedId);
                }
            }
        }

        private static void ApplyPendingCharacterSwap(string characterId)
        {
            LobbyPlayer3D.SyncLocalCharacterToNetwork(characterId);

            if (NetWorkManager.Instance == null || NetWorkManager.Instance.runner == null || !NetWorkManager.Instance.runner.IsRunning)
                return;

            if (NetWorkManager.Instance.runner.IsServer)
            {
                NetWorkManager.Instance.RespawnPlayerWithCharacter(NetWorkManager.Instance.runner.LocalPlayer, characterId);
            }
            else
            {
                var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
                foreach (var pc in players)
                {
                    if (pc != null && pc.Object != null && pc.Object.IsValid && pc.HasInputAuthority)
                    {
                        pc.RpcRequestCharacterChange(characterId);
                        break;
                    }
                }
            }
        }

        private void AcquireInputLock()
        {
            ReleaseInputLock();
            PlayerController localPlayer = FindLocalPlayerController();
            _lockedPlayer = localPlayer;
            _inputLockScope = new PlayerInputLockScope(localPlayer, lockMovement: true);
        }

        private static PlayerController FindLocalPlayerController()
        {
            var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null && (players[i].HasInputAuthority || players[i].Object == null || !players[i].Object.IsValid))
                {
                    return players[i];
                }
            }
            return null;
        }

        private void ReleaseInputLock()
        {
            _lockedPlayer = null;
            if (_inputLockScope != null)
            {
                _inputLockScope.Dispose();
                _inputLockScope = null;
            }
        }

        private void Update()
        {
            // If the local PlayerController was respawned (e.g. after Equip), re-acquire input lock on the new instance
            // so it doesn't fight with the modal over Cursor.lockState every frame.
            if (_lockedPlayer == null || !_lockedPlayer.gameObject.activeInHierarchy)
            {
                PlayerController currentLocal = FindLocalPlayerController();
                if (currentLocal != null && currentLocal != _lockedPlayer)
                {
                    AcquireInputLock();
                }
            }

            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        private void OnDestroy()
        {
            if (_studio != null)
            {
                Destroy(_studio.gameObject);
                _studio = null;
            }
        }

        public void SetOwnershipProvider(ICharacterOwnershipProvider provider)
        {
            _ownershipProvider = provider ?? new DefaultFreeOwnershipProvider();
            if (gameObject.activeInHierarchy)
            {
                RefreshUI();
            }
        }

        public void Open()
        {
            _isInitialized = true;
            if (catalog == null)
            {
                catalog = CharacterCatalog.Instance;
            }

            gameObject.SetActive(true);
            string currentEquippedId = PlayerProfileManager.GetSelectedCharacterId();
            _selectedDefinition = catalog != null ? catalog.GetById(currentEquippedId) : null;
            RefreshUI();
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void EnsureStudio()
        {
            if (_studio == null)
            {
                GameObject studioObj = new GameObject("CharacterPreviewStudio");
                _studio = studioObj.AddComponent<CharacterPreviewStudio>();
            }

            if (studioBackgroundTexture != null)
            {
                _studio.SetBackgroundTexture(studioBackgroundTexture);
            }

            if (fullScreenPreviewImage != null)
            {
                fullScreenPreviewImage.texture = _studio.Texture;
                fullScreenPreviewImage.color = Color.white;
            }
        }

        private void HideUnderlyingLobbyUI()
        {
            _hiddenLobbyObjects.Clear();
            Transform canvasRoot = transform.parent;
            if (canvasRoot == null) return;

            for (int i = 0; i < canvasRoot.childCount; i++)
            {
                Transform sibling = canvasRoot.GetChild(i);
                if (sibling == transform || !sibling.gameObject.activeSelf) continue;

                sibling.gameObject.SetActive(false);
                _hiddenLobbyObjects.Add(sibling.gameObject);
            }
        }

        private void RestoreUnderlyingLobbyUI()
        {
            for (int i = 0; i < _hiddenLobbyObjects.Count; i++)
            {
                if (_hiddenLobbyObjects[i] != null)
                {
                    _hiddenLobbyObjects[i].SetActive(true);
                }
            }
            _hiddenLobbyObjects.Clear();
        }

        private void RefreshUI()
        {
            if (catalog == null)
            {
                catalog = CharacterCatalog.Instance;
            }

            if (txtCoinBalance != null)
            {
                txtCoinBalance.text = $"{LobbyShopManager.GetCoins():N0} COIN";
            }

            RebuildCardsIfNeeded();

            if (_selectedDefinition == null && catalog != null)
            {
                _selectedDefinition = catalog.GetById(PlayerProfileManager.GetSelectedCharacterId());
            }

            UpdateDetailPanel();
            UpdateCardStates();
            Update3DPreview();
        }

        private void RebuildCardsIfNeeded()
        {
            if (catalog == null || cardContainer == null || cardPrefab == null) return;
            if (_spawnedCards.Count > 0) return;

            var all = catalog.GetAll();
            for (int i = 0; i < all.Count; i++)
            {
                var def = all[i];
                if (def == null) continue;

                var card = Instantiate(cardPrefab, cardContainer);
                card.gameObject.SetActive(true);
                card.Initialize(def, HandleCardSelected);
                _spawnedCards.Add(card);
            }
        }

        private void HandleCardSelected(CharacterDefinition definition)
        {
            if (definition == null) return;
            _selectedDefinition = definition;
            UpdateDetailPanel();
            UpdateCardStates();
            Update3DPreview();
        }

        private void HandleEquipClicked()
        {
            if (_selectedDefinition == null) return;

            if (!IsOwned(_selectedDefinition))
            {
                LobbyShopManager.PurchaseCharacter(_selectedDefinition.characterId, _selectedDefinition.price, (success, msg) =>
                {
                    if (txtCoinBalance != null)
                    {
                        txtCoinBalance.text = $"{LobbyShopManager.GetCoins():N0} COIN";
                    }

                    UpdateDetailPanel();
                    UpdateCardStates();

                    if (success)
                    {
                        ShowToast($"UNLOCKED: {_selectedDefinition.displayName.ToUpperInvariant()}!");
                    }
                    else
                    {
                        ShowToast(msg.ToUpperInvariant());
                    }
                });
                return;
            }

            PlayerProfileManager.SetSelectedCharacterId(_selectedDefinition.characterId);

            UpdateDetailPanel();
            UpdateCardStates();
            ShowToast($"EQUIPPED: {_selectedDefinition.displayName.ToUpperInvariant()} (CLOSE TO APPLY)");
        }

        private void UpdateDetailPanel()
        {
            if (_selectedDefinition == null) return;

            string equippedId = PlayerProfileManager.GetSelectedCharacterId();
            bool isOwned = IsOwned(_selectedDefinition);
            bool isEquipped = string.Equals(equippedId, _selectedDefinition.characterId, System.StringComparison.OrdinalIgnoreCase);

            if (txtCharacterName != null)
            {
                txtCharacterName.text = _selectedDefinition.displayName.ToUpperInvariant();
            }

            if (txtDescription != null)
            {
                txtDescription.text = _selectedDefinition.description;
            }

            if (txtStatusLine != null)
            {
                if (!isOwned)
                {
                    txtStatusLine.text = $"LOCKED • {_selectedDefinition.price:N0} COIN";
                    txtStatusLine.color = ColorLockedRed;
                }
                else if (isEquipped)
                {
                    txtStatusLine.text = "OWNED • EQUIPPED";
                    txtStatusLine.color = ColorEmerald;
                }
                else
                {
                    txtStatusLine.text = "OWNED";
                    txtStatusLine.color = ColorNeonCyan;
                }
            }

            if (btnEquip != null)
            {
                btnEquip.interactable = !isOwned || !isEquipped;
            }

            if (txtEquipLabel != null)
            {
                txtEquipLabel.text = !isOwned
                    ? $"BUY ({_selectedDefinition.price:N0} COIN)"
                    : (isEquipped ? "EQUIPPED" : "EQUIP");
                txtEquipLabel.color = isEquipped ? Color.white : new Color(0.02f, 0.05f, 0.09f, 1f);
            }

            if (imgEquipBackground != null)
            {
                imgEquipBackground.color = !isOwned
                    ? new Color(1f, 0.78f, 0.15f, 1f)
                    : (isEquipped ? ColorDarkSurface : ColorNeonCyan);
            }
        }

        private void UpdateCardStates()
        {
            string equippedId = PlayerProfileManager.GetSelectedCharacterId();
            string selectedId = _selectedDefinition != null ? _selectedDefinition.characterId : string.Empty;

            for (int i = 0; i < _spawnedCards.Count; i++)
            {
                var card = _spawnedCards[i];
                if (card == null) continue;

                var def = catalog != null ? catalog.GetById(card.CharacterId) : null;
                bool isSelected = string.Equals(card.CharacterId, selectedId, System.StringComparison.OrdinalIgnoreCase);
                bool isEquipped = string.Equals(card.CharacterId, equippedId, System.StringComparison.OrdinalIgnoreCase);
                bool isOwned = def != null && IsOwned(def);

                card.UpdateVisualState(isSelected, isEquipped, isOwned);
            }
        }

        private void Update3DPreview()
        {
            EnsureStudio();
            if (_studio != null && _selectedDefinition != null)
            {
                _studio.ShowCharacter(_selectedDefinition.lobbyVisualPrefab);
            }
        }

        private void PlayFadeIn()
        {
            if (modalCanvasGroup == null) return;
            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(FadeInRoutine());
        }

        private IEnumerator FadeInRoutine()
        {
            modalCanvasGroup.alpha = 0f;
            float elapsed = 0f;
            const float duration = 0.16f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                modalCanvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            modalCanvasGroup.alpha = 1f;
            _fadeCoroutine = null;
        }

        private void ShowToast(string message)
        {
            if (txtToast == null) return;
            if (_toastCoroutine != null) StopCoroutine(_toastCoroutine);
            _toastCoroutine = StartCoroutine(ToastRoutine(message));
        }

        private IEnumerator ToastRoutine(string message)
        {
            txtToast.text = message;
            txtToast.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(1.8f);
            txtToast.gameObject.SetActive(false);
            _toastCoroutine = null;
        }

        private bool IsOwned(CharacterDefinition definition)
        {
            if (definition == null) return false;
            return definition.unlockedByDefault || (_ownershipProvider != null && _ownershipProvider.IsOwned(definition.characterId));
        }
    }
}
