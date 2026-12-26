using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyNicknameModal : MonoBehaviour
    {
        public static LobbyNicknameModal Instance { get; private set; }

        [Header("Modal UI Elements")]
        [SerializeField] private GameObject dimBackground;
        [SerializeField] private RectTransform dialogCard;
        [SerializeField] private CanvasGroup dialogCanvasGroup;

        [Header("Input & Texts")]
        [SerializeField] private TMP_InputField inputNickname;
        [SerializeField] private TextMeshProUGUI txtCurrentName;
        [SerializeField] private TextMeshProUGUI txtErrorFeedback;

        [Header("Action Buttons")]
        [SerializeField] private Button btnConfirm;
        [SerializeField] private Button btnCancel;
        [SerializeField] private Button btnCloseX;

        private Coroutine activeAnimation;
        private bool isExplicitlyOpened = false;

        private void Awake()
        {
            Instance = this;
            EnsureCanvasGroup();
        }

        private void Start()
        {
            if (Application.isPlaying && !isExplicitlyOpened)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            EnsureCanvasGroup();
            BindListeners();
        }

        private void OnDisable()
        {
            UnbindListeners();
        }

        public void Open()
        {
            isExplicitlyOpened = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            EnsureCanvasGroup();
            BindListeners();

            string current = PlayerProfileManager.GetNickname();

            if (inputNickname != null)
            {
                inputNickname.text = current;
                inputNickname.characterLimit = PlayerProfileManager.MAX_NICKNAME_LENGTH;
                inputNickname.Select();
                inputNickname.ActivateInputField();
            }

            if (txtCurrentName != null)
            {
                txtCurrentName.text = $"Personal Nick Name: <color=#00F5FF>{current}</color>";
            }

            if (txtErrorFeedback != null)
            {
                txtErrorFeedback.text = string.Empty;
                txtErrorFeedback.gameObject.SetActive(false);
            }

            if (dimBackground != null) dimBackground.SetActive(true);
            if (dialogCard != null)
            {
                dialogCard.gameObject.SetActive(true);
                dialogCard.localScale = Vector3.one;
            }

            if (dialogCanvasGroup != null)
            {
                dialogCanvasGroup.alpha = 1f;
                dialogCanvasGroup.interactable = true;
                dialogCanvasGroup.blocksRaycasts = true;
            }

            if (dialogCard != null)
            {
                if (activeAnimation != null) StopCoroutine(activeAnimation);
                activeAnimation = StartCoroutine(AnimateOpen());
            }
        }

        public void Close()
        {
            if (activeAnimation != null)
            {
                StopCoroutine(activeAnimation);
                activeAnimation = null;
            }

            UnbindListeners();

            if (dialogCard != null)
            {
                dialogCard.localScale = Vector3.one;
                dialogCard.gameObject.SetActive(false);
            }

            if (dimBackground != null)
            {
                dimBackground.SetActive(false);
            }

            gameObject.SetActive(false);
            isExplicitlyOpened = false;
        }

        private bool _isSubmitting;

        public async void OnConfirmClicked()
        {
            if (_isSubmitting) return;
            string rawInput = inputNickname != null ? inputNickname.text : string.Empty;

            if (!PlayerProfileManager.ValidateNickname(rawInput, out string errorMsg))
            {
                ShowError(errorMsg);
                return;
            }

            string cleanName = PlayerProfileManager.NormalizeNickname(rawInput);

            if (ApiManager.Instance != null && ApiManager.HasValidServerSession)
            {
                _isSubmitting = true;
                if (btnConfirm != null) btnConfirm.interactable = false;
                try
                {
                    var (ok, err, savedName) = await ApiManager.Instance.PutUpdateUsernameAsync(cleanName);
                    if (!ok)
                    {
                        ShowError(string.IsNullOrWhiteSpace(err) ? "Could not update nickname." : err);
                        return;
                    }
                    if (!string.IsNullOrWhiteSpace(savedName)) cleanName = savedName;
                }
                finally
                {
                    _isSubmitting = false;
                    if (btnConfirm != null) btnConfirm.interactable = true;
                }
            }

            PlayerProfileManager.SetNickname(cleanName);
            SyncWithNetworkLobby(cleanName);
            if (LobbyCoordinator.Instance != null)
                LobbyCoordinator.Instance.UpdateAccountProfile();

            Close();
        }

        private void SyncWithNetworkLobby(string newName)
        {
            var p3DList = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (p3DList != null)
            {
                foreach (var p in p3DList)
                {
                    if (p != null && p.Object != null && p.Object.IsValid)
                    {
                        if (p.Object.HasInputAuthority || (p.Object.HasStateAuthority && p.Runner != null && p.Runner.IsServer))
                        {
                            if (p.Object.HasStateAuthority)
                            {
                                p.PlayerName = newName;
                            }
                            else
                            {
                                p.RpcSetPlayerInfo(newName);
                            }
                        }
                    }
                }
            }
        }

        private void ShowError(string msg)
        {
            if (txtErrorFeedback != null)
            {
                txtErrorFeedback.text = msg;
                txtErrorFeedback.gameObject.SetActive(true);
            }
            Debug.LogWarning($"[LobbyNicknameModal] Nickname entry error: {msg}");
        }

        public void BindListeners()
        {
            UnbindListeners();

            if (btnConfirm != null) btnConfirm.onClick.AddListener(OnConfirmClicked);
            if (btnCancel != null) btnCancel.onClick.AddListener(Close);
            if (btnCloseX != null) btnCloseX.onClick.AddListener(Close);

            if (inputNickname != null)
            {
                inputNickname.onSubmit.AddListener(_ => OnConfirmClicked());
            }

            if (dimBackground != null)
            {
                var dimBtn = dimBackground.GetComponent<Button>();
                if (dimBtn != null) dimBtn.onClick.AddListener(Close);
            }
        }

        public void UnbindListeners()
        {
            if (btnConfirm != null) btnConfirm.onClick.RemoveListener(OnConfirmClicked);
            if (btnCancel != null) btnCancel.onClick.RemoveListener(Close);
            if (btnCloseX != null) btnCloseX.onClick.RemoveListener(Close);

            if (inputNickname != null)
            {
                inputNickname.onSubmit.RemoveAllListeners();
            }

            if (dimBackground != null)
            {
                var dimBtn = dimBackground.GetComponent<Button>();
                if (dimBtn != null) dimBtn.onClick.RemoveListener(Close);
            }
        }

        private IEnumerator AnimateOpen()
        {
            if (dialogCard == null) yield break;

            EnsureCanvasGroup();

            float duration = 0.15f;
            float elapsed = 0f;

            dialogCard.localScale = Vector3.one * 0.95f;
            if (dialogCanvasGroup != null) dialogCanvasGroup.alpha = 0.5f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3);

                dialogCard.localScale = Vector3.LerpUnclamped(Vector3.one * 0.95f, Vector3.one, ease);
                if (dialogCanvasGroup != null)
                {
                    dialogCanvasGroup.alpha = Mathf.Lerp(0.5f, 1f, ease);
                }
                yield return null;
            }

            dialogCard.localScale = Vector3.one;
            if (dialogCanvasGroup != null) dialogCanvasGroup.alpha = 1f;
            activeAnimation = null;
        }

        private void EnsureCanvasGroup()
        {
            if (dialogCard != null && dialogCanvasGroup == null)
            {
                dialogCanvasGroup = dialogCard.GetComponent<CanvasGroup>();
                if (dialogCanvasGroup == null)
                {
                    dialogCanvasGroup = dialogCard.gameObject.AddComponent<CanvasGroup>();
                }
            }
        }
    }
}
