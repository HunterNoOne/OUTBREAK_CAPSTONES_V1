using Fusion;
using OUTBREAK.Character;
using OUTBREAK.Core;
using UnityEngine;
using TMPro;

namespace OUTBREAK.Lobby
{
    public class LobbyPlayer3D : NetworkBehaviour
    {
        [Networked, OnChangedRender(nameof(OnPlayerInfoChanged))]
        public string PlayerName { get; set; }

        [Networked, OnChangedRender(nameof(OnPlayerInfoChanged))]
        public PlayerRole Role { get; set; }

        [Networked, OnChangedRender(nameof(OnPlayerInfoChanged))]
        public NetworkBool IsReady { get; set; }

        [Networked, OnChangedRender(nameof(OnSelectedMapChanged))]
        public int SelectedMapIndex { get; set; }

        [Networked, OnChangedRender(nameof(OnMap2OwnershipChanged))]
        public NetworkBool HasPurchasedMap2 { get; set; }

        [Networked, OnChangedRender(nameof(OnSelectedCharacterChanged))]
        public NetworkString<_32> SelectedCharacterId { get; set; }

        [Header("UI")]
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI roleText;

        [Header("Character Visual")]
        [SerializeField] private Transform characterVisualRoot;

        private GameObject _spawnedCharacterVisual;
        private string _appliedCharacterId;

        private void OnEnable()
        {
            PlayerProfileManager.OnNicknameChanged -= HandleNicknameChanged;
            PlayerProfileManager.OnNicknameChanged += HandleNicknameChanged;
            PlayerProfileManager.OnCharacterChanged -= HandleCharacterChanged;
            PlayerProfileManager.OnCharacterChanged += HandleCharacterChanged;
        }

        private void OnDisable()
        {
            PlayerProfileManager.OnNicknameChanged -= HandleNicknameChanged;
            PlayerProfileManager.OnCharacterChanged -= HandleCharacterChanged;
        }

        private void HandleCharacterChanged(string newCharacterId)
        {
            if (Object != null && Object.IsValid && (Object.HasInputAuthority || (Object.HasStateAuthority && Runner != null && Runner.IsServer)))
            {
                if (Object.HasStateAuthority)
                {
                    ApplyCharacterSelectionOnServer(newCharacterId);
                }
                else
                {
                    RpcSetSelectedCharacter(newCharacterId);
                }
            }
        }

        private void HandleNicknameChanged(string newName)
        {
            if (Object != null && Object.IsValid && (Object.HasInputAuthority || (Object.HasStateAuthority && Runner != null && Runner.IsServer)))
            {
                if (Object.HasStateAuthority)
                {
                    PlayerName = newName;
                }
                else
                {
                    RpcSetPlayerInfo(newName);
                }
            }
        }

        public override void Spawned()
        {
            if (Object.HasInputAuthority || (Object.HasStateAuthority && Runner != null && Runner.IsServer))
            {
                string myName = PlayerProfileManager.GetNickname();
                bool hasMap2 = LobbyShopManager.IsMapPurchased(1);
                string myCharacterId = PlayerProfileManager.GetSelectedCharacterId();

                if (Object.HasStateAuthority)
                {
                    PlayerName = myName;
                    HasPurchasedMap2 = hasMap2;
                    SelectedCharacterId = myCharacterId;
                }
                else
                {
                    RpcSetPlayerInfo(myName);
                    RpcSetMap2Purchased(hasMap2);
                    RpcSetSelectedCharacter(myCharacterId);
                }
            }

            if (!Object.HasStateAuthority)
            {
                var hostPlayer = GetHostPlayer();
                if (hostPlayer != null)
                {
                    var mapMod = FindAnyObjectByType<LobbyMapModule>();
                    if (mapMod != null) mapMod.SetMapIndex(hostPlayer.SelectedMapIndex);
                }
            }
            
            UpdateUI();
            ApplyCharacterVisual(SelectedCharacterId.ToString());
            var rosterInit = FindAnyObjectByType<LobbyPlayerRosterModule>();
            if (rosterInit != null) rosterInit.RefreshRoster();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            var roster = FindAnyObjectByType<LobbyPlayerRosterModule>();
            if (roster != null) roster.RefreshRoster();
        }

        [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
        public void RpcSetPlayerInfo(string name)
        {
            PlayerName = name;
        }

        [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
        public void RpcSetReady(NetworkBool ready)
        {
            IsReady = ready;
        }

        [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
        public void RpcSetMap2Purchased(NetworkBool purchased)
        {
            HasPurchasedMap2 = purchased;
        }

        [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
        public void RpcSetSelectedCharacter(NetworkString<_32> characterId)
        {
            ApplyCharacterSelectionOnServer(characterId.ToString());
        }

        private void ApplyCharacterSelectionOnServer(string characterId)
        {
            string cleanId = string.IsNullOrWhiteSpace(characterId)
                ? PlayerProfileManager.DEFAULT_CHARACTER_ID
                : characterId.Trim();

            if (!string.Equals(SelectedCharacterId.ToString(), cleanId, System.StringComparison.OrdinalIgnoreCase))
            {
                SelectedCharacterId = cleanId;
                if (IsReady)
                {
                    IsReady = false;
                }

                if (Object != null && Object.IsValid && NetWorkManager.Instance != null)
                {
                    NetWorkManager.Instance.RespawnPlayerWithCharacter(Object.InputAuthority, cleanId);
                }
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        public void RpcSetRole(PlayerRole newRole)
        {
            Role = newRole;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        public void RpcSyncSelectedMap(int mapIndex)
        {
            SelectedMapIndex = mapIndex;
            var mapModule = FindAnyObjectByType<LobbyMapModule>();
            if (mapModule != null) mapModule.SetMapIndex(mapIndex);
        }

        private void OnPlayerInfoChanged()
        {
            UpdateUI();
            var roster = FindAnyObjectByType<LobbyPlayerRosterModule>();
            if (roster != null) roster.RefreshRoster();
        }

        private void OnSelectedMapChanged()
        {
            var mapModule = FindAnyObjectByType<LobbyMapModule>();
            if (mapModule != null) mapModule.SetMapIndex(SelectedMapIndex);
        }

        private void OnMap2OwnershipChanged()
        {
            var matchStart = FindAnyObjectByType<LobbyMatchStartModule>();
            if (matchStart != null) matchStart.RefreshMatchButtonState();
        }

        private void OnSelectedCharacterChanged()
        {
            ApplyCharacterVisual(SelectedCharacterId.ToString());
            var roster = FindAnyObjectByType<LobbyPlayerRosterModule>();
            if (roster != null) roster.RefreshRoster();
        }

        private void ApplyCharacterVisual(string characterId)
        {
            if (characterVisualRoot == null) return;

            var catalog = CharacterCatalog.Instance;
            if (catalog == null) return;

            var definition = catalog.GetById(characterId);
            if (definition == null || definition.lobbyVisualPrefab == null) return;

            if (string.Equals(_appliedCharacterId, definition.characterId, System.StringComparison.OrdinalIgnoreCase)
                && _spawnedCharacterVisual != null)
            {
                return;
            }

            if (_spawnedCharacterVisual != null)
            {
                Destroy(_spawnedCharacterVisual);
            }

            _spawnedCharacterVisual = Instantiate(definition.lobbyVisualPrefab, characterVisualRoot);
            _spawnedCharacterVisual.transform.localPosition = Vector3.zero;
            _spawnedCharacterVisual.transform.localRotation = Quaternion.identity;
            _spawnedCharacterVisual.transform.localScale = Vector3.one;
            _appliedCharacterId = definition.characterId;
        }

        public static void SyncLocalCharacterToNetwork(string characterId)
        {
            var players = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (players == null) return;

            foreach (var p in players)
            {
                if (p == null || p.Object == null || !p.Object.IsValid) continue;
                if (p.Object.HasInputAuthority || (p.Object.HasStateAuthority && p.Runner != null && p.Runner.IsServer))
                {
                    if (p.Object.HasStateAuthority)
                    {
                        p.ApplyCharacterSelectionOnServer(characterId);
                    }
                    else
                    {
                        p.RpcSetSelectedCharacter(characterId);
                    }
                    break;
                }
            }
        }

        public static void SyncLocalMap2OwnershipToNetwork()
        {
            bool hasMap2 = LobbyShopManager.IsMapPurchased(1);
            var players = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (players != null)
            {
                foreach (var p in players)
                {
                    if (p != null && p.Object != null && p.Object.IsValid)
                    {
                        if (p.Object.HasInputAuthority || (p.Object.HasStateAuthority && p.Runner != null && p.Runner.IsServer))
                        {
                            if (p.Object.HasStateAuthority)
                            {
                                p.HasPurchasedMap2 = hasMap2;
                            }
                            else
                            {
                                p.RpcSetMap2Purchased(hasMap2);
                            }
                            break;
                        }
                    }
                }
            }
        }

        public static LobbyPlayer3D GetHostPlayer()
        {
            var players = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            foreach (var p in players)
            {
                if (p.Object != null && p.Object.HasStateAuthority)
                    return p;
            }
            return null;
        }

        private void UpdateUI()
        {
            if (nameText != null)
                nameText.text = PlayerName;

            if (roleText != null)
                roleText.text = Role == PlayerRole.Unassigned ? "Waiting for assigning Role..." : Role.ToString();
        }
    }
}
