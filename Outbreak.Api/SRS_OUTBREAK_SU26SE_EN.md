# **Software Requirements Specification**

_Project: OUTBREAK – An Asymmetric Multiplayer Game (Outbreak Containment & Educational Awareness Simulation) | Code: SU26SE490 | Version 1.0 | 2026-07-13_

# **1\. Introduction**

## **1.1 Purpose**

This Software Requirements Specification (SRS) defines the functional and non-functional requirements for OUTBREAK, an asymmetric multiplayer game built with Unity and Photon Fusion 2, supported by an ASP.NET Core 8 / Firebase backend. It is intended to guide the design, implementation, and testing of the system and to serve as an agreement between the development team and the supervisor(s) on what the system will do.

## **1.2 Document Scope**

This document covers the client application (Unity, Windows x64), the backend REST API (ASP.NET Core 8), and the cloud services it depends on (Photon Fusion 2 Cloud, Firebase Authentication, Firebase Firestore). It covers three gameplay factions (Survivor, Infected, Disease Control Agency), the AI Guard subsystem, and the Educational Awareness System that delivers public-health content to players.

## **1.3 Definitions, Acronyms, and Abbreviations**

| **Term** | **Definition** |
| --- | --- |
| DCA | Disease Control Agency — the third faction responsible for monitoring, contact tracing, and issuing emergency policies. |
| Survivor | A player faction that repairs the generator and attempts to escape the map. |
| Infected | A player faction that spreads the virus and incapacitates Survivors. |
| AI Guard | A Host-authoritative NPC agent dispatched by the DCA to patrol and apprehend suspected-infected players. |
| Contact Tracing | The DCA mechanic of marking suspected-infected players and following their movement trail. |
| Incapacitation | A 30-second unconscious state a Survivor enters after contact with an Infected; can be reversed with a Vaccine Item. |
| Photon Fusion 2 | The real-time multiplayer networking SDK used for state synchronization (Host Mode / Shared State). |
| \[Networked\] | A Fusion 2 attribute marking a property whose value is automatically synchronized across clients. |
| \[Rpc\] | A Fusion 2 attribute marking a method as a typed remote procedure call between client and Host. |
| Host Migration | The process by which Fusion 2 transfers Host authority to another client if the original Host disconnects. |
| FSM | Finite State Machine — used to drive AI Guard behavior (Patrol → Investigate → Apprehend). |
| NavMesh | Unity's navigation mesh system used for AI pathfinding. |
| ELO | A relative skill-rating system used to compute the leaderboard ranking. |
| Knowledge Archive | The in-game collection of unlocked educational documents about public health topics. |
| Educational Insight | A short, contextual message linking a match outcome or failure state to a real public-health concept. |

## **1.4 References**

- Capstone Project Register – OUTBREAK (SU26SE490).
- Photon Fusion 2 Official Documentation (doc.photonengine.com).
- Firebase Documentation (firebase.google.com/docs).
- ASP.NET Core 8 Documentation (learn.microsoft.com/aspnet/core).

## **1.5 Document Overview**

Section 2 gives an overall description of the product. Section 3 details the system's functional requirements grouped by feature. Section 4 specifies external interfaces. Section 5 specifies non-functional requirements. Section 6 covers data and other requirements. An appendix provides supporting reference material.

# **2\. Overall Description**

## **2.1 Product Perspective**

Asymmetrical multiplayer games have become widely popular globally (e.g., Pandemic Board Game, Among Us, Dead by Daylight). OUTBREAK is a game with a three-faction architecture, where Survivors, Infected, and a Disease Control Agency (DCA) simultaneously pursue independent and conflicting goals within a biological pandemic containment scenario. Survivors attempt to repair the facility's generator and escape, Infected agents try to spread the virus and incapacitate Survivors (causing them to become unconscious or switch to the Infected side), while the DCA monitors the outbreak, performs contact tracing, issues emergency policies, and directs AI Guards to isolate suspected-infected individuals in order to contain the outbreak within acceptable limits. There is no deadly combat — all interactions result in incapacitation, infection, or quarantine, making the theme suitable for an academic setting.

Beyond entertainment, OUTBREAK integrates an Educational Awareness System that introduces players to real-world public health concepts such as contact tracing, isolation, outbreak containment, vaccination, and crisis decision-making. Contextual tips, in-match policies with trade-off explanations, collectible knowledge documents, short quizzes, and post-match educational insights are woven directly into gameplay, so players absorb public-health knowledge without interrupting the core game loop.

Built on Unity with Photon Fusion 2 (Shared State / Host Mode) for deterministic real-time multiplayer networking and a Full Stack backend comprising ASP.NET Core 8 REST API with Firebase Firestore and Authentication, the project investigates core computer science challenges including: multi-faction state synchronization via \[Networked\] properties and \[Rpc\] typed remote calls, server-authoritative game logic with client-side prediction and rollback, host migration, persistent leaderboard and match history management, server-driven item/content spawn configuration, NavMesh-based tactical AI, and a data-driven educational content delivery pipeline.

## **2.2 Product Functions**

- Real-time asymmetric multiplayer session hosted via Photon Fusion 2 (lobby, matchmaking, role assignment).
- Survivor gameplay: movement, inventory, generator repair, incapacitation/revival.
- Infected gameplay: high-speed movement, virus spread, noise alerts.
- Disease Control Agency (DCA) gameplay: tactical dashboard, environment control, AI command, contact tracing, emergency policies.
- AI Guard subsystem: NavMesh-based patrol, investigation, and apprehension.
- Server-driven item spawn configuration and match statistics (leaderboard, match history).
- Educational Awareness System: loading tips, knowledge collection, quizzes, end-match insights, “Did You Know” facts, educational feedback on failure.

## **2.3 User Classes and Characteristics**

| **User Class** | **Characteristics** |
| --- | --- |
| Survivor Player | Casual to core players seeking objective-based, tension-driven gameplay; needs clear feedback on repair progress and incapacitation state. |
| Infected Player | Players seeking a stealth/hunter role; needs clear feedback on target proximity and noise detection. |
| DCA Player | Players seeking a strategic/management role; needs an overview interface (map, cameras, policies) rather than direct-control mechanics. |
| System Administrator / DevOps | Maintains backend deployment, Firestore configuration, and educational content updates without requiring a client rebuild. |

## **2.4 Operating Environment**

- Client: Windows 10/11 x64, minimum Intel i5 Gen 8+, RAM 8GB, GTX 1050 Ti+.
- Backend: ASP.NET Core 8 REST API deployed on Azure App Service (Student) or Railway (free tier).
- Cloud services: Photon Fusion 2 Cloud (Asia – Singapore region), Firebase Authentication, Firebase Firestore.

## **2.5 Design and Implementation Constraints**

- Networking must use Photon Fusion 2 in Host Mode / Shared State topology; game logic must be server-authoritative on the Host.
- Backend must be implemented in ASP.NET Core 8 (C#) with Firestore as the persistence layer.
- Educational content (tips, quizzes, knowledge documents, facts) must be data-driven and updatable without a client rebuild.
- The game must not depict lethal violence; all negative outcomes are limited to incapacitation, infection/conversion, or quarantine.

## **2.6 Assumptions and Dependencies**

- Assumes availability and sufficient quota of the Photon Cloud free tier for development and testing.
- Assumes availability and sufficient quota of the Firebase free tier (Spark plan) for Authentication and Firestore.
- Assumes players have a stable broadband internet connection.

# **3\. System Features (Functional Requirements)**

Each feature group below corresponds to a functional module of the system. Priority indicates relative implementation importance for the capstone milestone plan.

## **FR-01: Lobby & Network Management (Photon Fusion 2) (Priority: High)**

- FR-01.1: Player creates (Host) or joins a session (Client) using a Room Code via runner.StartGame(GameMode.Host) / StartGame(GameMode.Client) with Photon Fusion 2.
- FR-01.2: Ready State of all Clients synchronized via \[Networked\] PlayerNetworkState.IsReady — no Custom Room Properties required.
- FR-01.3: Host (HasStateAuthority) assigns Roles (Survivor / Infected / DCA) and spawns player NetworkObjects, then calls runner.LoadScene().

## **FR-02: Survivor Mechanics (Priority: High)**

- FR-02.1: Movement: Walk / Run / Crouch + Stamina. Synchronized via Fusion 2 NetworkTransform and NetworkAnimator. Client-side prediction with rollback enabled.
- FR-02.2: Inventory System: Pick up, hold, and use items (Flashlight, Repair Kit, Distraction Stone). State stored via \[Networked\] Inventory0/1 on PlayerNetworkState.
- FR-02.3: Generator Repair: Mini-game/QTE accumulates repair progress; sent to Host via RPC_Survivor_UpdateRepair; Host updates \[Networked\] RepairProgress on Generator.
- FR-02.4: Incapacitation: Survivors hit by Infected enter a 30-second incapacitation state (unconscious). Teammates can revive them with a Vaccine Item within this window. If not revived, they are converted to the Infected faction and continue playing.

## **FR-03: Infected Mechanics (Priority: High)**

- FR-03.1: Movement at high speed with elevated jump ability. Parameters configured via ScriptableObject.
- FR-03.2: Virus Spread: On contact with a Survivor, send RPC_Infected_SpreadVirus to Host. Host validates proximity, sets IsIncapacitated = true on target \[Networked\]. No lethal attack — target is rendered unconscious or converted.
- FR-03.3: Noise Indicator: RPC_Infected_NoiseAlert broadcast when Survivors run or make sound; shows noise ring on Infected HUD to assist tracking.

## **FR-04: Disease Control Agency (DCA) Mechanics (Priority: High)**

- FR-04.1: Tactical Dashboard: Top-down map overview, switch between security cameras in real time.
- FR-04.2: Environment Control: Open/lock doors, toggle power zones via RPC_GM_ToggleDoor / RPC_GM_TogglePower → Host applies \[Networked\] state.
- FR-04.3: AI Commander: Click position on map to order AI Guards to patrol or intercept via RPC_GM_CommandGuard → Host redirects NavMeshAgent.
- FR-04.4: Contact Tracing: DCA can mark suspected-infected players on the tactical map and follow their movement trail to identify possible contact chains, reflecting the real-world contact-tracing process.
- FR-04.5: Emergency Policy System: DCA can enact in-match policies (Emergency Lockdown, Evacuation Order, Power Restriction, Medical Supply Distribution). Each policy shows a short trade-off explanation (e.g., “Lockdown helps reduce disease transmission but may delay evacuation.”) so players understand that outbreak-response decisions always involve trade-offs.

## **FR-05: AI Guard System (Priority: High)**

- FR-05.1: Pathfinding via Unity NavMesh + NavMeshAgent. AI runs locally on Host only. Position synchronized via \[Networked\] GuardPosition on AIGuardController.
- FR-05.2: FSM 3 states: Patrol → Investigate → Apprehend (quarantine detected player — no lethal force). FSMState stored as \[Networked\] enum.

## **FR-06: Item Spawn System (Server-Driven) (Priority: Medium)**

- FR-06.1: On match start, Host calls GET /api/items/spawn-config to retrieve item types and spawn rates from server.
- FR-06.2: Host spawns Item NetworkObjects at predefined SpawnPoints according to config; Item.IsPickedUp \[Networked\] synced automatically.

## **FR-07: Match History & Leaderboard (Priority: Medium)**

- FR-07.1: On match end, Host POSTs MatchResult to /api/match/result (matchId, duration, winning faction, player list with roles and outcome).
- FR-07.2: Players can view last 10 matches via GET /api/match/history?uid={uid} and leaderboard via GET /api/leaderboard?limit=50.

## **FR-08: Educational Awareness System (Priority: Medium)**

- FR-08.1: Loading Screen Tips — while a scene loads, the game displays randomized public-health tips (e.g., “Wash your hands frequently.”, “Vaccination reduces severe illness.”, “Early isolation slows disease spread.”, “Cooperation is essential during outbreaks.”) without affecting gameplay.
- FR-08.2: Knowledge Collection — collectible in-map documents (Medical Report, Research Note, Virus Journal, Emergency Manual) unlock corresponding entries in the “Knowledge Archive,” covering virus transmission, quarantine, vaccination, epidemic response, and public health, encouraging map exploration alongside knowledge discovery.
- FR-08.3: Educational Quiz — minigames or terminals present short public-health questions (e.g., “Which action helps reduce virus spread?”). Correct answers grant a Repair Speed Bonus, Extra EXP, or a Small Buff; incorrect answers carry no penalty, keeping the experience positive.
- FR-08.4: End Match Report — after each match, the game shows Match Statistics (Survivors Escaped, Survivors Infected, Survivors Rescued, Quarantined Targets, Containment Rate) together with an Educational Insight that connects the result to a real public-health concept (e.g., “Quick quarantine significantly reduced virus transmission.”).
- FR-08.5: Did You Know — after the match report, a random public-health fact is displayed (e.g., “Viruses require a host to reproduce.”, “Vaccination protects both individuals and communities.”, “Early medical intervention improves recovery.”, “Contact tracing helps prevent large outbreaks.”), so players learn something new each match.
- FR-08.6: Educational Feedback — when a Survivor is not rescued in time and converts to Infected, the game replaces a plain “You Died” screen with a contextual message (e.g., “Medical assistance was not provided in time. Early treatment and timely rescue can significantly improve recovery.”), turning failure into an educational moment rather than a simple Game Over screen.

# **4\. External Interface Requirements**

## **4.1 User Interfaces**

- Lobby UI: room creation/join, ready state, leaderboard, match history, player profile.
- In-match HUD: role-specific HUD for Survivor (stamina, inventory, repair progress), Infected (noise ring), and DCA (tactical dashboard, camera feed, policy panel).
- Educational UI: loading screen tip overlay, Knowledge Archive panel, quiz prompt, end-match report with Educational Insight and “Did You Know” panel.

## **4.2 Hardware Interfaces**

Standard keyboard, mouse, and a network adapter capable of a broadband internet connection.

## **4.3 Software Interfaces**

The backend exposes the following REST endpoints, secured with a Firebase ID Token (Bearer):

| **Method** | **Endpoint** | **Description** |
| --- | --- | --- |
| POST | /api/auth/verify | Verify a Firebase ID Token and return the user profile. |
| GET | /api/items/spawn-config | Retrieve item types and spawn rates for the current map. |
| GET | /api/educational/content-config | Retrieve loading tips, quiz bank, knowledge archive entries, and “Did You Know” facts. |
| POST | /api/match/result | Submit the result of a completed match (matchId, duration, winning faction, player list). |
| GET | /api/match/history?uid={uid} | Retrieve the last 10 matches played by a given user. |
| GET | /api/leaderboard?limit=50 | Retrieve the top N players ranked by ELO rating. |

## **4.4 Communication Interfaces**

- Real-time game state: UDP-based transport via Photon Fusion 2 Cloud relay (Asia – Singapore region).
- Backend communication: HTTPS/REST (JSON payloads) between the client and the ASP.NET Core 8 API.

# **5\. Non-Functional Requirements**

## **5.1 Performance**

- NFR-01: Game runs stably ≥60 FPS on mid-range hardware (Intel i5 Gen 8+, RAM 8GB, GTX 1050 Ti+).
- NFR-02: Ping ≤100ms via Photon Cloud (Asia – Singapore). Fusion 2 client-side prediction masks residual latency. API response ≤500ms.

## **5.2 Configurability & Maintainability**

- NFR-03: All game parameters stored in ScriptableObject. Item spawn config fetched from server (Firestore via API) — tunable without client rebuild.
- NFR-06: Educational content (loading tips, quiz questions, knowledge documents, “Did You Know” facts) is data-driven and stored server-side (Firestore) so it can be updated or localized without a client rebuild.

## **5.3 Security**

- NFR-04: Security: All API endpoints require valid Firebase ID Token (Bearer). ASP.NET Core verifies via Firebase Admin SDK. Fusion 2 Host authority prevents client-side state tampering.

## **5.4 Reliability**

- NFR-05: Reliability: Fusion 2 Host Migration handles Host disconnection automatically via HostMigrationToken snapshot. Match result POST retries up to 3 times with exponential backoff.

## **5.5 Usability**

- New players must be able to understand their faction's core objective within the first 30 seconds of a match via HUD prompts.
- Educational content must not block or delay core gameplay actions (non-intrusive delivery).

## **5.6 Portability**

The client targets Windows x64 for the capstone milestone; the Unity project structure allows future ports to other desktop platforms with minimal platform-specific code changes.

# **6\. Other Requirements**

## **6.1 Data Requirements**

Firestore collections and their key fields:

| **Collection** | **Key Fields** |
| --- | --- |
| users | uid, username, email, avatarUrl, eloRating, createdAt |
| match_history | matchId, players\[\], winningFaction, duration, timestamp |
| leaderboard | uid, eloRating, wins, losses, rank |
| items_config | itemId, itemType, spawnRate, mapId |
| educational_content | contentId, type (tip / quiz / knowledge / didYouKnow), text, category |

## **6.2 Content & Compliance Requirements**

The game must remain appropriate for an academic environment: no lethal combat, no graphic violence. Educational content sourced for the Knowledge Archive and quizzes must be factually accurate and cite general public-health knowledge.

# **Appendix A – Traceability Note**

Detailed gameplay design, narrative framing, and educational-content wording for the features listed in Section 3 are specified in the accompanying Game Design Document (GDD) for OUTBREAK.