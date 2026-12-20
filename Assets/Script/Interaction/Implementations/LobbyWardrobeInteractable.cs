using Outbreak.Interaction;
using OUTBREAK.Lobby;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OUTBREAK.Interaction
{
    [RequireComponent(typeof(Collider))]
    public class LobbyWardrobeInteractable : MonoBehaviour, ILocalClientInteractable
    {
        [SerializeField] private string interactionPrompt = "Open Wardrobe";
        [SerializeField] private LobbyCharacterSelectModal characterSelectModal;
        [SerializeField] private float fallbackInteractRadius = 3.2f;

        private PlayerController _cachedLocalPlayer;

        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        private void Update()
        {
            var modal = ResolveModal();
            if (modal == null || modal.gameObject.activeSelf) return;

            bool pressedE = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            if (!pressedE) return;

            Transform playerTransform = ResolveLocalPlayerTransform();
            if (playerTransform == null) return;

            float sqrDist = (playerTransform.position - transform.position).sqrMagnitude;
            if (sqrDist <= fallbackInteractRadius * fallbackInteractRadius)
            {
                OpenWardrobe();
            }
        }

        public string GetInteractionPrompt(PlayerController player)
        {
            var modal = ResolveModal();
            if (modal != null && modal.gameObject.activeSelf) return string.Empty;
            return interactionPrompt;
        }

        public bool CanInteract(PlayerController player)
        {
            var modal = ResolveModal();
            return modal != null && !modal.gameObject.activeSelf;
        }

        public void OnInteract(PlayerController player)
        {
            OpenWardrobe();
        }

        public void OnLocalInteract(PlayerController player)
        {
            OpenWardrobe();
        }

        public void OnHoldProgress(PlayerController player, float progress) { }

        public void OnCancelInteract(PlayerController player) { }

        private void OpenWardrobe()
        {
            var modal = ResolveModal();
            if (modal != null)
            {
                modal.Open();
            }
        }

        private Transform ResolveLocalPlayerTransform()
        {
            if (_cachedLocalPlayer != null && _cachedLocalPlayer.Object != null && _cachedLocalPlayer.Object.IsValid && _cachedLocalPlayer.HasInputAuthority)
            {
                return _cachedLocalPlayer.transform;
            }

            var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p != null && (p.HasInputAuthority || p.Object == null || !p.Object.IsValid))
                {
                    _cachedLocalPlayer = p;
                    return p.transform;
                }
            }

            return Camera.main != null ? Camera.main.transform : null;
        }

        private LobbyCharacterSelectModal ResolveModal()
        {
            if (characterSelectModal != null) return characterSelectModal;
            if (LobbyCharacterSelectModal.Instance != null) return LobbyCharacterSelectModal.Instance;
            characterSelectModal = FindAnyObjectByType<LobbyCharacterSelectModal>(FindObjectsInactive.Include);
            return characterSelectModal;
        }
    }
}
