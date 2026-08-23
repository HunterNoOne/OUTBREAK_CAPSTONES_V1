# **Game Design Document**

_Project: OUTBREAK – An Asymmetric Multiplayer Game (Outbreak Containment & Educational Awareness Simulation) | Code: SU26SE490 | Version 1.0 | 2026-07-13_

# **1\. Game Overview**

## **1.1 High Concept**

OUTBREAK is a 3-faction asymmetric multiplayer game in which Survivors repair and escape, the Infected spread a virus, and a Disease Control Agency (DCA) monitors and contains the outbreak. Unlike typical horror-survival titles, OUTBREAK reframes the antagonist faction as a public-health authority, and folds real-world epidemic-response concepts directly into its mechanics and feedback systems.

## **1.2 Genre & Platform**

Genre: Asymmetric multiplayer / social deduction-adjacent survival. Platform: PC (Windows x64). Players per match: up to 3 factions, multiple players per faction, networked via Photon Fusion 2.

## **1.3 Target Audience**

Players aged 13+ who enjoy asymmetric multiplayer games (Dead by Daylight, Among Us) and are interested in cooperative, tension-driven gameplay without graphic violence. Secondary audience: educators looking for a game-based tool to introduce public-health concepts.

## **1.4 Unique Selling Points**

- Three distinct faction playstyles (objective-based, stealth/hunter, strategic/management) in a single match.
- Non-lethal conflict resolution — incapacitation, conversion, and quarantine replace killing, keeping the theme academic-friendly.
- An Educational Awareness System woven into core feedback loops (loading tips, quizzes, end-match insights) rather than bolted on as a separate mode.

## **1.5 Educational Objective**

Beyond entertainment, OUTBREAK is designed as an Educational Awareness System that helps players engage with real-world public-health concepts, including disease prevention, contact tracing, quarantine and outbreak containment, vaccination, cooperation during emergencies, and decision-making under crisis conditions. Loading-screen tips, collectible knowledge documents, in-match quizzes, and post-match educational insights turn every match into an opportunity to learn, without disrupting the core gameplay loop.

# **2\. Story & World**

## **2.1 Setting / Premise**

A contained research or industrial facility experiences a localized biological outbreak. A small number of personnel have been exposed to an infectious agent; the facility's Disease Control Agency (DCA) is activated to monitor the situation while unexposed personnel (Survivors) attempt to restore power and evacuate before containment protocols escalate.

## **2.2 Tone**

Tense but non-graphic. The atmosphere draws from outbreak-thriller and facility-containment fiction, while all consequences within the fiction remain non-lethal (incapacitation, quarantine) to match the educational framing.

# **3\. Core Gameplay**

## **3.1 Match Flow**

- Lobby: players create or join a room via Room Code and select a preferred role; Host assigns final roles (Survivor / Infected / DCA).
- Early game: Survivors explore and begin repairing generators; Infected scout for targets; DCA reviews camera feeds and the tactical map.
- Mid game: contact events occur (incapacitation, conversion); DCA may enact emergency policies and dispatch AI Guards; Survivors coordinate revivals.
- End game: match ends when Survivors escape, all Survivors are converted, or a time limit is reached; the End Match Report and Educational Insight are shown.

## **3.2 Win / Lose Conditions**

| **Faction** | **Win Condition** |
| --- | --- |
| Survivor | A majority of Survivors repair enough generators to activate the decontamination stations and unlock the exit, then escape through it before being converted. |
| Infected | All Survivors are converted to Infected before escaping. |
| Disease Control Agency (DCA) | The outbreak is contained within the match time limit (containment rate above threshold, achieved via quarantine and policy use). |

## **3.3 Core Loop**

Explore → Act on faction objective (repair / spread / monitor) → React to opposing factions (avoid, chase, or contain) → Encounter educational touchpoint (tip, document, quiz) → Match resolution → Educational Insight & “Did You Know” → Return to lobby with updated leaderboard/profile.

# **4\. Factions & Mechanics**

## **4.1 Survivor**

- FR-02.1: Movement: Walk / Run / Crouch + Stamina. Synchronized via Fusion 2 NetworkTransform and NetworkAnimator. Client-side prediction with rollback enabled.
- FR-02.2: Inventory System: Pick up, hold, and use items (Flashlight, Repair Kit, Distraction Stone). State stored via \[Networked\] Inventory0/1 on PlayerNetworkState.
- FR-02.3: Generator Repair: Mini-game/QTE accumulates repair progress; sent to Host via RPC_Survivor_UpdateRepair; Host updates \[Networked\] RepairProgress on Generator. Each completed generator also activates a local decontamination station (slows nearby Infected); once enough generators/stations are active (threshold scales with Survivor count), the exit unlocks and Survivors must reach and pass through it to win.
- FR-02.4: Incapacitation: Survivors hit by Infected enter a 30-second incapacitation state (unconscious). Teammates can revive them with a Vaccine Item within this window. If not revived, they are converted to the Infected faction and continue playing.
- FR-02.5: Vaccine Point Economy: Completing repair/quiz/contribution actions grants Vaccine Points. Points are spent at a Tablet/Crafting Table to gacha or craft cosmetic items and light non-combat support items (e.g., slow-spray charges). Items that meaningfully affect combat (e.g., Vaccine Item) must be earned in-match, never purchased, keeping the system non pay-to-win.

## **4.2 Infected**

- FR-03.1: Movement at high speed with elevated jump ability. Parameters configured via ScriptableObject.
- FR-03.2: Virus Spread: On contact with a Survivor, send RPC_Infected_SpreadVirus to Host. Host validates proximity, sets IsIncapacitated = true on target \[Networked\]. No lethal attack — target is rendered unconscious or converted.
- FR-03.3: Noise Indicator: RPC_Infected_NoiseAlert broadcast when Survivors run or make sound; shows noise ring on Infected HUD to assist tracking.

## **4.3 Disease Control Agency (DCA)**

- FR-04.1: Tactical Dashboard: Top-down map overview, switch between security cameras in real time.
- FR-04.2: Environment Control: Open/lock doors, toggle power zones via RPC_GM_ToggleDoor / RPC_GM_TogglePower → Host applies \[Networked\] state.
- FR-04.3: AI Commander: Click position on map to order AI Guards to patrol or intercept via RPC_GM_CommandGuard → Host redirects NavMeshAgent.
- FR-04.4: Contact Tracing: DCA can mark suspected-infected players on the tactical map and follow their movement trail to identify possible contact chains, reflecting the real-world contact-tracing process.
- FR-04.5: Emergency Policy System: DCA can enact in-match policies (Emergency Lockdown, Evacuation Order, Power Restriction, Medical Supply Distribution). Each policy shows a short trade-off explanation (e.g., “Lockdown helps reduce disease transmission but may delay evacuation.”) so players understand that outbreak-response decisions always involve trade-offs.
- FR-04.6: Auto-DCA Fallback Mode: If no player is assigned to DCA, the Host runs a rule-based/FSM controller that enacts policies from FR-04.5 on a fixed cycle and drives AI Guards on a default patrol pattern, so a match remains playable without a DCA player.

## **4.4 AI Guard (NPC)**

- FR-05.1: Pathfinding via Unity NavMesh + NavMeshAgent. AI runs locally on Host only. Position synchronized via \[Networked\] GuardPosition on AIGuardController.
- FR-05.2: FSM 3 states: Patrol → Investigate → Apprehend (quarantine detected player — no lethal force). FSMState stored as \[Networked\] enum.

# **5\. Educational Awareness System**

This system is the game's core differentiator: rather than a separate learning mode, public-health concepts are delivered through contextual, low-friction touchpoints throughout the match.

## **5.1 Loading Screen Tips**

FR-08.1: Loading Screen Tips — while a scene loads, the game displays randomized public-health tips (e.g., “Wash your hands frequently.”, “Vaccination reduces severe illness.”, “Early isolation slows disease spread.”, “Cooperation is essential during outbreaks.”) without affecting gameplay.

## **5.2 Knowledge Collection**

FR-08.2: Knowledge Collection — collectible in-map documents (Medical Report, Research Note, Virus Journal, Emergency Manual) unlock corresponding entries in the “Knowledge Archive,” covering virus transmission, quarantine, vaccination, epidemic response, and public health, encouraging map exploration alongside knowledge discovery.

## **5.3 Educational Quiz**

FR-08.3: Educational Quiz — minigames or terminals present short public-health questions (e.g., “Which action helps reduce virus spread?”). Correct answers grant a Repair Speed Bonus, Extra EXP, or a Small Buff; incorrect answers carry no penalty, keeping the experience positive.

## **5.4 End Match Report & Educational Insight**

FR-08.4: End Match Report — after each match, the game shows Match Statistics (Survivors Escaped, Survivors Infected, Survivors Rescued, Quarantined Targets, Containment Rate) together with an Educational Insight that connects the result to a real public-health concept (e.g., “Quick quarantine significantly reduced virus transmission.”).

## **5.5 Did You Know**

FR-08.5: Did You Know — after the match report, a random public-health fact is displayed (e.g., “Viruses require a host to reproduce.”, “Vaccination protects both individuals and communities.”, “Early medical intervention improves recovery.”, “Contact tracing helps prevent large outbreaks.”), so players learn something new each match.

## **5.6 Educational Feedback on Failure**

FR-08.6: Educational Feedback — when a Survivor is not rescued in time and converts to Infected, the game replaces a plain “You Died” screen with a contextual message (e.g., “Medical assistance was not provided in time. Early treatment and timely rescue can significantly improve recovery.”), turning failure into an educational moment rather than a simple Game Over screen.

# **6\. Level / Map Design**

- A single modular facility map divided into zones: entry, generator rooms, security/camera hub, medical bay, and exit points.
- Door and power-zone control points are distributed so DCA environment-control actions meaningfully affect Survivor and Infected routes.
- Knowledge-collection documents (Medical Report, Research Note, Virus Journal, Emergency Manual) are placed at low-traffic points to reward exploration.
- Item and Knowledge-document spawn points use the server-driven configuration described in FR-06, enabling rebalancing without a client rebuild.

# **7\. UI/UX Design**

- Lobby: room code entry/display, ready toggle, leaderboard (Top 50), match history (last 10), player profile.
- Survivor HUD: stamina bar, inventory slots, generator repair progress indicator, incapacitation timer.
- Infected HUD: noise-ring indicator, target proximity cue.
- DCA Dashboard: top-down tactical map, camera switcher, door/power toggles, AI Guard command panel, policy enactment panel with trade-off text.
- Educational overlays: non-blocking loading-tip banner, Knowledge Archive browsable panel, quiz prompt with two response buttons (no penalty state), end-match report panel, “Did You Know” card.

# **8\. Art & Audio Direction**

Development follows a Greybox-first approach: primitive geometry stands in for final assets during the first four weeks so that networking and gameplay logic are validated early. Once mechanics are stable, a grounded, slightly desaturated industrial/medical-facility art style will be applied, with audio cues (footsteps, alarms, ambient hum) prioritized for gameplay-critical feedback (e.g., the Infected noise indicator) over decorative sound design.

# **9\. Progression & Meta Systems**

- ELO-based leaderboard (Top 50) reflecting relative skill across matches.
- Match history (last 10 matches) showing role, outcome, and duration.
- Player profile: username, avatar, win rate, rank.
- Knowledge Archive persists unlocked entries across matches as a personal collection.

# **10\. Technical Overview**

OUTBREAK is built on Unity (C#) with Photon Fusion 2 for server-authoritative real-time networking, and a Full Stack backend (ASP.NET Core 8 + Firebase). Detailed functional and non-functional requirements, API contracts, and data schema are specified in the companion Software Requirements Specification (SRS) for this project.

# **11\. Production Plan**

- Task 1: System architecture design, 3-faction game flow, and requirement analysis (URS, SRS/GDD, Network Design). Fusion 2 App ID + Firebase project setup.
- Task 2: Lobby & Matchmaking: Host/Join via Photon Fusion 2, \[Networked\] Ready State sync, automatic role assignment. Firebase Auth integration (register/login). ASP.NET Core scaffold + /api/auth/verify.
- Task 3: Survivor mechanics: movement, stamina, inventory, Generator repair mini-game/QTE, Incapacitation + Revival (Vaccine item).
- Task 4: Infected mechanics: high-speed movement, Virus Spread via RPC (incapacitation/conversion), Noise Indicator, conversion flow.
- Task 5: Disease Control Agency (DCA) mechanics: Tactical Dashboard, security camera switching, door/power zone control, Contact Tracing tools, Emergency Policy System, AI Commander interface.
- Task 6: AI Guard system: NavMesh pathfinding (Host-only), FSM Patrol → Investigate → Apprehend, Field of View, \[Networked\] GuardPosition sync.
- Task 7: Server-driven Item Spawn (GET /api/items/spawn-config). Leaderboard API. Educational Awareness System integration (Loading Tips, Knowledge Archive, Quiz, End Match Insight, Did You Know, Educational Feedback). Map, character, animation import. Bandwidth optimization.
- Task 8: Integration testing, bug fixing, balancing via ScriptableObject + Firestore items_config/educational_content. Final Windows x64 build. API deployment.
- Task 9: Complete project documentation: URS, SRS/GDD, Architecture, Network Design, DB Schema, API Contract (Swagger), Test Report, Installation Guide, User Manual, and Educational Content Design (Knowledge Archive entries, quiz question bank, tip library).

The project applies a Greybox-first development strategy: all network and gameplay logic will be fully implemented using primitive geometry in the first 4 weeks before art assets are imported, ensuring technical milestones are not blocked by asset production. Prototype LAN testing is scheduled from Week 3 to validate Photon Fusion 2 synchronization early. The ASP.NET Core API and Firebase project will be scaffolded in parallel from Week 3–4. Periodic playtesting sessions from Week 11 will be used to balance faction power via ScriptableObject configuration files and server-side items_config/educational_content in Firestore.

# **12\. Risks & Mitigations**

| **Risk** | **Mitigation** |
| --- | --- |
| Photon Cloud / Firebase free-tier quota limits reached during testing. | Monitor usage from Week 3; scope playtests; upgrade tier only if necessary. |
| Networking synchronization bugs discovered late. | Greybox-first strategy validates Fusion 2 sync via LAN prototype from Week 3. |
| Educational content feels disconnected from gameplay. | All educational touchpoints are tied to concrete in-match events (loading, collection, failure, match end) rather than shown independently. |
| Faction balance issues found during playtesting. | Server-side items_config/educational_content and ScriptableObject parameters allow tuning without a client rebuild. |