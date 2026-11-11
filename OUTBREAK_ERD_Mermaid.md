# OUTBREAK ERD – MERMAID SOURCE CODES (UML CLASS & ERD NOTATION)
**Project:** OUTBREAK – Asymmetric Multiplayer Horror-Survival Game  
**Target Environment:** Pipeline & Flow theo bộ Scene `Assets/Scenes/Trieu/V3` (`Trieu_Login` -> `Trieu_Lobby_V2` -> `Map_bio_1_V3`)  
**Specification:** Full System Overview & Sub-system Module Breakdowns theo Scene thực tế của Trieu/V3

---

## 1. Scene Pipeline Tổng Quan trong `Assets/Scenes/Trieu/V3`

Bộ scene chuẩn hoạt động của game gồm 3 scene liên hoàn trong thư mục `Assets/Scenes/Trieu/V3`:
1. **Scene 1: `Trieu_Login.unity`** – Xác thực người dùng, OTP registration, phiên làm việc đơn thiết bị (`ApiManager`, `FirebaseAuthManager`, `SessionManager`, `LoginUIController`).
2. **Scene 2: `Trieu_Lobby_V2.unity`** – Tạo/tham gia phòng Photon Fusion, đồng bộ Ready, chọn map, deterministic role distribution (`NetworkManager`, `LobbyCoordinator`, `LobbyPlayerRosterModule`).
3. **Scene 3: `Map_bio_1_V3.unity`** – Gameplay chính 3 Phase: Item Spawning (Backend sync), Mạng lưới Task & Minigames (PowerGrid, Circuits, MixingStation, Drain, Wires), Inventory Strategy và Di tản Helipad (`SpawnConfigFetcher`, `ItemSpawnerSystem`, `TaskManager`, `PowerGridManager`, `ChemicalMixingStation`, `EvacuationHelipad`).

```mermaid
flowchart LR
    subgraph Scene1 ["1. Trieu_Login.unity"]
        A1[LoginUIController] --> A2[ApiManager / FirebaseAuthManager]
        A2 --> A3[SessionManager Heartbeat]
    end

    subgraph Scene2 ["2. Trieu_Lobby_V2.unity"]
        B1[NetworkManager Fusion Host] --> B2[LobbyCoordinator]
        B2 --> B3[LobbyPlayerState Roster]
        B3 --> B4[RoleAssigner: DCA / Infected / Survivor]
    end

    subgraph Scene3 ["3. Map_bio_1_V3.unity"]
        C1[SpawnConfigFetcher] --> C2[ItemSpawnerSystem]
        C3[TaskManager] --> C4[PowerGrid & Tasks]
        C4 --> C5[ChemicalMixingStation & Helipad]
        C6[PlayerState & InventoryManager]
    end

    Scene1 -->|Token & SessionId OK| Scene2
    Scene2 -->|All Ready & Start Match| Scene3
```

---

## 2. System Overview ERD cho Bộ Scene `Trieu/V3` (UML Class Diagram)

Sơ đồ thể hiện sự liên kết chặt chẽ giữa **Dữ liệu đám mây (Cloud Firestore & Firebase Auth)**, **Dữ liệu cấu hình Assets (ScriptableObjects)** và **Các thực thể đồng bộ mạng (Photon Fusion NetworkBehaviours)** xuất hiện trực tiếp trong `Assets/Scenes/Trieu/V3`.

```mermaid
classDiagram
    direction TB

    %% ------------------------------------------------------------------------
    %% CLOUD DATA LAYER (Firebase Auth & Firestore)
    %% ------------------------------------------------------------------------
    namespace Cloud_Firebase_Firestore {
        class FirebaseAuthUser {
            +string uid [PK]
            +string email [AK]
            +string passwordHash
            +Map customClaims
            +boolean disabled
        }

        class users {
            +string uid [PK, FK]
            +string username
            +string email [AK]
            +string avatarUrl
            +double eloRating
            +string role
            +boolean isBanned
            +string activeSessionId
            +string provider
            +Timestamp createdAt
            +Timestamp lastLoginAt
        }

        class email_otps {
            +string email [PK]
            +string otp
            +string username
            +boolean isUsed
            +Timestamp createdAt
            +Timestamp expiresAt
        }

        class items_config {
            +string itemId [PK]
            +string itemType
            +integer maxCount
            +double spawnRate
            +string mapId
        }

        class match_history {
            +string matchId [PK]
            +integer durationSeconds
            +string winningFaction
            +integer survivorEscapedCount
            +double containmentRate
            +string mapId
            +Timestamp createdAt
        }

        class educational_content {
            +string contentId [PK]
            +string type
            +string question
            +Array~string~ options
            +integer correctAnswerIndex
            +string explanation
            +string category
            +string source
            +string text
        }

        class system_config {
            +string configId [PK]
            +boolean aiEnabled
            +integer aiChancePercent
        }
    }

    %% ------------------------------------------------------------------------
    %% UNITY CLIENT ASSET CONFIGURATIONS (ScriptableObjects)
    %% ------------------------------------------------------------------------
    namespace Unity_Asset_Definitions {
        class ItemData {
            <<ScriptableObject>>
            +string itemId [PK]
            +string itemName
            +string description
            +ItemType itemType
            +ItemActionType actionType
            +EquipSlot equipSlot
            +int maxStack
            +NetworkObject dropPrefab
            +float throwForce
        }

        class CraftingRecipe {
            <<ScriptableObject>>
            +string recipeId [PK]
            +string displayName
            +CraftingStationType stationType
            +float craftDuration
            +int skillPointCost
            +string outputItemId [FK]
            +int outputAmount
        }

        class CraftingIngredient {
            <<struct>>
            +string itemId [FK]
            +int amount
        }
    }

    %% ------------------------------------------------------------------------
    %% SCENE 1: Trieu_Login Controllers
    %% ------------------------------------------------------------------------
    namespace Scene_Trieu_Login {
        class ApiManager {
            <<MonoBehaviour>>
            +string apiBaseUrl
            +PostLoginAsync()
            +PostRegisterSendOtpAsync()
            +PostRegisterConfirmAsync()
            +PostValidateSessionAsync()
        }

        class SessionManager {
            <<MonoBehaviour>>
            -float checkInterval = 5f
            -string loginSceneName = "Trieu_Login"
            +StartMonitoring()
            +StopMonitoring()
            -HeartbeatLoop()
        }
    }

    %% ------------------------------------------------------------------------
    %% SCENE 2: Trieu_Lobby_V2 Controllers
    %% ------------------------------------------------------------------------
    namespace Scene_Trieu_Lobby_V2 {
        class LobbyCoordinator {
            <<MonoBehaviour>>
            +string SelectedMapId
            +UpdatePlayerRoster()
            +OnStartMatchButtonClicked()
        }

        class LobbyPlayerState {
            <<NetworkBehaviour>>
            +PlayerRef PlayerRef [Networked]
            +string PlayerNickname [Networked]
            +bool IsReady [Networked]
            +PlayerRole AssignedRole [Networked]
        }
    }

    %% ------------------------------------------------------------------------
    %% SCENE 3: Map_bio_1_V3 Networked Gameplay Entities
    %% ------------------------------------------------------------------------
    namespace Scene_Map_bio_1_V3 {
        class SpawnConfigFetcher {
            <<MonoBehaviour>>
            +string apiUrl
            +FetchAndSpawn()
            -MergeWithFallback()
        }

        class ItemSpawnerSystem {
            <<NetworkBehaviour>>
            +StartSpawning(configs)
            +SpawnItemAtPoint()
        }

        class TaskManager {
            <<NetworkBehaviour>>
            +float MatchTimer [Networked] = 900f
            +MatchAct CurrentAct [Networked]
            +bool PowerRestored [Networked]
            +bool VaccineSynthesized [Networked]
            +RegisterTask(GameTaskObject task)
            +CompleteTask(string taskId)
        }

        class GameTaskObject {
            <<NetworkBehaviour>>
            +string taskId [PK]
            +TaskCategory category
            +bool isMandatory
            +bool isCompleted [Networked]
            +ExecuteTaskInteraction()
        }

        class PowerGridManager {
            <<NetworkBehaviour>>
            +bool MainGeneratorRunning [Networked]
            +int RepairedCircuitsCount [Networked]
            +RestorePower()
        }

        class ChemicalMixingStation {
            <<NetworkBehaviour>>
            +bool HasRequiredPhials [Networked]
            +bool HasFormulaDocument [Networked]
            +float ThermalProgress [Networked]
            +bool IsStabilized [Networked]
            +CompoundMasterVaccine()
        }

        class EvacuationHelipad {
            <<NetworkBehaviour>>
            +float EvacProgress [Networked]
            +bool IsContested [Networked]
            +bool ExtractionComplete [Networked]
            +TriggerExtraction(PlayerState player)
        }

        class PlayerState {
            <<NetworkBehaviour>>
            +float Health [Networked]
            +float Stamina [Networked]
            +float InfectionProgress [Networked]
            +bool IsIncapped [Networked]
            +int SkillPoints [Networked]
            +PlayerRole CurrentRole [Networked]
        }

        class InventoryManager {
            <<NetworkBehaviour>>
            +InventorySlot[16] Slots [Networked]
            +int HeldSlotIndex [Networked]
            +PickUpItem()
            +DropItem()
            +UseHeldItem()
        }
    }

    %% ========================================================================
    %% RELATIONSHIPS & DATA MULTIPLICITIES (UML ASSOCIATION & COMPOSITION)
    %% ========================================================================

    %% Auth & Login Scene Connections
    FirebaseAuthUser "1" -- "1" users : validates_and_syncs
    users "1" ..> "0..*" email_otps : generates_and_verifies
    ApiManager ..> users : fetches_profile
    SessionManager ..> users : polls_activeSessionId_5s

    %% Lobby Scene Connections
    LobbyCoordinator "1" *-- "0..6" LobbyPlayerState : synchronizes_roster
    LobbyPlayerState ..> users : identifies_via_uid

    %% Map_bio_1_V3 Connections: Items & Economy
    items_config "1" ..> "1" SpawnConfigFetcher : delivers_json_distribution
    SpawnConfigFetcher ..> ItemSpawnerSystem : passes_merged_configs
    ItemSpawnerSystem ..> ItemData : instantiates_world_prefabs
    CraftingRecipe "1" *-- "1..*" CraftingIngredient : composed_of
    CraftingIngredient "0..*" ..> "1" ItemData : consumes
    CraftingRecipe "0..*" ..> "1" ItemData : produces

    %% Map_bio_1_V3 Connections: Task & Facility Progression
    TaskManager "1" *-- "1..*" GameTaskObject : tracks_all_tasks
    TaskManager --> PowerGridManager : Phase1_Power_Restoration
    TaskManager --> ChemicalMixingStation : Phase2_Synthesis
    TaskManager --> EvacuationHelipad : Phase3_Extraction

    %% Player & Inventory
    PlayerState "1" *-- "1" InventoryManager : owns_16_slots
    InventoryManager ..> ItemData : holds_item_references
    ChemicalMixingStation ..> ItemData : requires_formula_and_phials
    EvacuationHelipad ..> ItemData : requires_item_vaccine_ultra

    %% Telemetry
    TaskManager ..> match_history : reports_outcome_post_match
    users "0..*" ..> "0..*" match_history : player_participation
```

---

## 3. Module Chi Tiết Cho Từng Scene Trong `Trieu/V3`

### 3.1 Scene 1: `Trieu_Login.unity` (Authentication & Session Enforcement)

```mermaid
classDiagram
    direction LR

    class FirebaseAuthUser {
        +string uid [PK]
        +string email [AK]
        +string passwordHash
        +Map customClaims
    }

    class users {
        +string uid [PK, FK]
        +string username
        +string email [AK]
        +string activeSessionId
        +string role
    }

    class email_otps {
        +string email [PK]
        +string otp(6)
        +Timestamp expiresAt
    }

    class ApiManager {
        +PostLoginAsync()
        +PostRegisterSendOtpAsync()
        +PostRegisterConfirmAsync()
    }

    class SessionManager {
        -float checkInterval = 5f
        -HeartbeatLoop()
        +HandleSessionKicked()
    }

    FirebaseAuthUser "1" <--> "1" users : 1:1 Identity Match
    users "1" ..> "0..*" email_otps : OTP Verification
    ApiManager --> users : Authenticate / Upsert
    SessionManager ..> users : Ping activeSessionId every 5s
```

---

### 3.2 Scene 2: `Trieu_Lobby_V2.unity` (Photon Fusion Matchmaking & Role Distribution)

```mermaid
classDiagram
    direction TB

    class LobbyCoordinator {
        +string SelectedMapId = "Map_bio_1_V3"
        +UpdatePlayerRoster()
        +CheckAllPlayersReady()
        +AutoAssignRoles()
    }

    class LobbyPlayerState {
        <<NetworkBehaviour>>
        +PlayerRef PlayerRef [Networked]
        +string PlayerNickname [Networked]
        +bool IsReady [Networked]
        +PlayerRole AssignedRole [Networked]
    }

    class RoleAssigner {
        <<Static Utility>>
        +AutoAssign(List~LobbyPlayerState~ roster)
        %% Rule: 1 DCA, 1 Infected, 2..4 Survivors
    }

    LobbyCoordinator "1" *-- "1..6" LobbyPlayerState : manages_roster
    LobbyCoordinator --> RoleAssigner : delegates_role_split
```

---

### 3.3 Scene 3: `Map_bio_1_V3.unity` (Authoritative Item Economy & Spawning)

```mermaid
classDiagram
    direction LR

    class items_config {
        <<Firestore Collection>>
        +string itemId [PK]
        +string itemType
        +int maxCount
        +double spawnRate
        +string mapId
    }

    class SpawnConfigFetcher {
        <<MonoBehaviour>>
        +string apiUrl = "http://localhost:5126/api/admin/items"
        +List~ItemSpawnConfig~ defaultFallbackConfigs
        +FetchAndSpawn()
        -MergeWithFallback()
    }

    class ItemSpawnerSystem {
        <<NetworkBehaviour>>
        +StartSpawning(configs)
    }

    class ItemData {
        <<ScriptableObject>>
        +string itemId [PK]
        +string itemName
        +ItemType itemType
        +NetworkObject dropPrefab
    }

    items_config ..> SpawnConfigFetcher : HTTP GET JSON
    SpawnConfigFetcher --> ItemSpawnerSystem : passes authoritative configs
    ItemSpawnerSystem ..> ItemData : spawns DropPrefabs on map points
```

---

### 3.4 Scene 3: `Map_bio_1_V3.unity` (3-Phase Facility Tasks & Evacuation Progression)

```mermaid
classDiagram
    direction TB

    class TaskManager {
        <<NetworkBehaviour>>
        +float MatchTimer = 900f [Networked]
        +MatchAct CurrentAct [Networked]
        +bool PowerRestored [Networked]
        +bool VaccineSynthesized [Networked]
        +CompleteTask(string taskId)
    }

    class PowerGridManager {
        <<Phase 1: Power Restoration>>
        +bool MainGeneratorRunning
        +int RepairedCircuitsCount
        +RestorePower()
    }

    class ChemicalMixingStation {
        <<Phase 2: Master Vaccine Synthesis>>
        +bool HasFormulaDocument
        +bool HasRequiredPhials
        +float ThermalProgress
        +CompoundMasterVaccine()
    }

    class EvacuationHelipad {
        <<Phase 3: Extraction>>
        +float EvacProgress
        +bool IsContested (7m radius)
        +bool ExtractionComplete
    }

    class GameTaskObject {
        +string taskId [PK]
        +TaskCategory category
        +bool isMandatory
        +bool isCompleted
    }

    TaskManager "1" *-- "1..*" GameTaskObject : aggregates_facility_tasks
    TaskManager --> PowerGridManager : Governs Phase 1
    TaskManager --> ChemicalMixingStation : Governs Phase 2
    TaskManager --> EvacuationHelipad : Governs Phase 3
```
