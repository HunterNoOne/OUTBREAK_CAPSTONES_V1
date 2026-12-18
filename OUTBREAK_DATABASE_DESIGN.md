# OUTBREAK — Database Design Specification

## 1. Overview
- **Database Engine:** Google Cloud Firestore (NoSQL Document Database)
- **Access Pattern:** All sensitive writes (authentication sessions, match rewards, coin transactions, quiz analytics, admin configurations) are routed through the **ASP.NET Core 8 Backend (`Outbreak.Api`)** using Firebase Admin SDK & Firestore Atomic Transactions.
- **Total Collections:** 7 root collections + 1 user subcollection (`users/{uid}/wrong_questions`).

---

## 2. Collection Specifications (Data Dictionary)

### 2.1 `users`
Stores player/admin accounts, wallet balance, unlocked maps, session state, and aggregated educational quiz statistics.

| Field Name | Data Type | Key / Constraint | Description |
|---|---|---|---|
| `uid` | `string` | **PK** (Document ID) | Unique Firebase Authentication UID |
| `username` | `string` | Required | In-game display name |
| `email` | `string` | Unique, Required | Account email address |
| `avatarUrl` | `string` | Optional | Profile avatar image URL |
| `role` | `string` | Required | Role: `player`, `manager`, or `admin` |
| `isBanned` | `bool` | Default: `false` | Account ban flag enforced by `FirebaseRequestAuthenticator` |
| `linkedGoogleUid` | `string` | Optional | Linked Google account UID |
| `activeSessionId` | `string` | Optional | Active login session ID (single-device validation) |
| `coins` | `int` | Default: `1000` | Current in-game currency balance |
| `unlockedMaps` | `int[]` | Default: `[0]` | List of unlocked map IDs |
| `quizTotalAnswered` | `int` | Default: `0` | Total in-match/practice quiz questions answered |
| `quizTotalCorrect` | `int` | Default: `0` | Total quiz questions answered correctly |
| `quizAccuracyRate` | `double` | Default: `0.0` | Overall quiz accuracy percentage (`0–100`) |
| `quizCategoryStats` | `map` | Optional | Per-category `{ answered, correct }` breakdown |
| `createdAt` | `timestamp` | Required | Account creation timestamp |
| `lastLoginAt` | `timestamp` | Required | Most recent login timestamp |
| `lastUpdated` | `timestamp` | Optional | Last profile/wallet update timestamp |

---

### 2.2 `users/{uid}/wrong_questions` (Subcollection)
Stores missed quiz questions per user to power the Lobby **Review Wrong Answers** mode. Automatically deleted once answered correctly.

| Field Name | Data Type | Key / Constraint | Description |
|---|---|---|---|
| `contentId` | `string` | **PK, FK** → `educational_content.contentId` | Document ID matching the missed quiz question |
| `category` | `string` | Required | Topic category (`epidemiology`, `vaccination`, `prevention`, `quarantine`, `contact_tracing`, `general`) |
| `wrongCount` | `int` | Required (`>= 1`) | Number of times the user missed this question |
| `lastWrongAt` | `timestamp` | Required | Timestamp of the most recent wrong attempt |

---

### 2.3 `educational_content`
Stores the quiz question pool (manual/seeded and Gemini AI-generated) along with global question analytics.

| Field Name | Data Type | Key / Constraint | Description |
|---|---|---|---|
| `contentId` | `string` | **PK** (Document ID) | Unique question identifier |
| `type` | `string` | Required | Content type (`quiz`) |
| `question` | `string` | Required | Question prompt text |
| `options` | `string[4]` | Required | Four multiple-choice answer options |
| `correctIndex` | `int` | Required (`0–3`) | Zero-based index of the correct option |
| `explanation` | `string` | Optional | Medical/epidemiological explanation shown after answering |
| `category` | `string` | Required | Knowledge category |
| `aiGenerated` | `bool` | Default: `false` | `true` if generated via Gemini AI |
| `totalAttempts` | `int` | Default: `0` | Total player attempts across all sessions |
| `correctCount` | `int` | Default: `0` | Total correct answers |
| `wrongCount` | `int` | Default: `0` | Total wrong answers |
| `createdAt` | `timestamp` | Required | Creation timestamp |

---

### 2.4 `system_config`
Stores runtime backend configuration managed from `Outbreak.AdminWeb` (e.g. document `ai_settings`).

| Field Name | Data Type | Key / Constraint | Description |
|---|---|---|---|
| `configId` | `string` | **PK** (Document ID) | Configuration key (e.g. `ai_settings`) |
| `aiEnabled` | `bool` | Default: `true` | Enables/disables dynamic Gemini AI quiz generation |
| `aiChancePercent` | `int` | Range: `0–100` | Probability (%) of triggering AI question generation |
| `updatedAt` | `timestamp` | Required | Last configuration update timestamp |

---

### 2.5 `match_history`
Stores completed multiplayer match telemetry, outcomes, and per-player performance & coin rewards.

| Field Name | Data Type | Key / Constraint | Description |
|---|---|---|---|
| `matchId` | `string` | **PK** (Document ID) | Unique match identifier |
| `mapId` | `string` | **FK** | Map identifier played |
| `mapName` | `string` | Required | Human-readable map name |
| `mode` | `string` | Optional | Match mode |
| `winningFaction` | `string` | Required | Winning faction (`Survivor` / `Infected`) |
| `endReason` | `string` | Optional | End condition (e.g. `ContainmentWin`, `OutbreakWin`, `TimeUp`) |
| `durationSeconds` | `int` | Required (`>= 0`) | Total match duration in seconds |
| `playerCount` | `int` | Required (`>= 1`) | Number of players in the match |
| `survivorsEscapedCount` | `int` | Default: `0` | Number of escaped survivors |
| `survivorsConvertedCount` | `int` | Default: `0` | Number of survivors converted to Infected |
| `containmentRate` | `double` | Default: `0.0` | Containment performance metric |
| `quizTotalCorrect` | `int` | Default: `0` | Total quiz questions answered correctly in the match |
| `quizTotalWrong` | `int` | Default: `0` | Total quiz questions answered incorrectly in the match |
| `players` | `array<map>` | Required | Per-player records (`uid`, `username`, `startingRole`, `finalRole`, `outcome`, `tasksCompleted`, `rescues`, `downsInflicted`, `conversionsInflicted`, `quizCorrectCount`, `quizWrongCount`, `coinsAwarded`) |
| `startedAt` | `timestamp` | Optional | Match start time |
| `endedAt` | `timestamp` | Optional | Match end time |
| `createdAt` | `timestamp` | Required | Record creation time |

---

### 2.6 `shop_items`
Stores the authoritative catalog of purchasable maps managed by Admins and synced to Unity Clients.

| Field Name | Data Type | Key / Constraint | Description |
|---|---|---|---|
| `mapId` | `int` | **PK** (Document ID) | Unique integer Map ID (`0`, `1`, `2`, ...) |
| `name` | `string` | Required | Display name shown in Unity Shop & AdminWeb |
| `price` | `int` | Required (`>= 0`) | Purchase price in Coins |
| `isActive` | `bool` | Default: `true` | Whether the map is currently listed for sale |
| `updatedAt` | `timestamp` | Required | Last catalog update timestamp |

---

### 2.7 `shop_transactions`
Immutable audit log of all map purchases written atomically inside the Firestore purchase transaction.

| Field Name | Data Type | Key / Constraint | Description |
|---|---|---|---|
| `transactionId` | `string` | **PK** (Document ID) | Auto-generated Firestore transaction document ID |
| `uid` | `string` | **FK** → `users.uid` | Buyer's Firebase UID |
| `mapId` | `int` | **FK** → `shop_items.mapId` | Purchased Map ID |
| `username` | `string` | Required | Snapshot of buyer's username at purchase time |
| `mapName` | `string` | Required | Snapshot of map name at purchase time |
| `price` | `int` | Required (`> 0`) | Coins deducted |
| `coinsBefore` | `int` | Required | Buyer's coin balance before purchase |
| `coinsAfter` | `int` | Required | Buyer's coin balance after purchase |
| `purchasedAt` | `timestamp` | Required | Purchase timestamp |

---

### 2.8 `items_config`
Stores global in-match item spawn rules per map, served to Unity via `GET /api/admin/game/items?mapId=...`.

| Field Name | Data Type | Key / Constraint | Description |
|---|---|---|---|
| `itemId` | `string` | **PK** (Document ID) | Unique item spawn config identifier |
| `itemType` | `string` | Required | Item type identifier |
| `maxCount` | `int` | Required (`>= 1`) | Maximum instances spawned per match |
| `spawnRate` | `double` | Range: `0.0–1.0` | Spawn probability |
| `mapId` | `string` | Required | Target map scene key (e.g. `Map1_MedicalFacility`) |

---

### 2.9 `payment_orders`
Stores PayOS VietQR coin top-up orders and idempotent payment settlement records.

| Field Name | Data Type | Key / Constraint | Description |
|---|---|---|---|
| `orderCode` | `long` | **PK** (Document ID) | Unique numeric PayOS order code |
| `uid` | `string` | **FK** → `users.uid` | Buyer's Firebase UID |
| `username` | `string` | Required | Snapshot of buyer's username |
| `packageId` | `string` | Required | Coin pack ID (`coins_1000`, `coins_2500`, `coins_7000`) |
| `amountVnd` | `int` | Required (`> 0`) | Order amount in VND |
| `coins` | `int` | Required (`> 0`) | Coins credited upon `PAID` webhook |
| `status` | `string` | Required | `PENDING` or `PAID` |
| `checkoutUrl` | `string` | Optional | PayOS hosted checkout link |
| `qrImageUrl` | `string` | Optional | VietQR image URL rendered in Unity |
| `createdAt` | `timestamp` | Required | Order creation time |
| `paidAt` | `timestamp` | Optional | Webhook settlement timestamp |

---

## 3. Relationship Summary
| Source | Multiplicity | Target | Relationship Type |
|---|---|---|---|
| `users` | `1 : 0..*` | `users / wrong_questions` | Composition (Subcollection) |
| `educational_content` | `1 : 0..*` | `users / wrong_questions` | Reference (`contentId`) |
| `system_config` | `«configures»` | `educational_content` | Dependency (AI generation settings) |
| `users` | `1 : 0..*` | `shop_transactions` | Association (`uid`) |
| `shop_items` | `1 : 0..*` | `shop_transactions` | Association (`mapId`) |
| `users` | `1..* : 0..*` | `match_history` | Association (`players[].uid`) |
| `items_config` | `«configures»` | `match_history` | Dependency (In-match spawn rules per map) |
