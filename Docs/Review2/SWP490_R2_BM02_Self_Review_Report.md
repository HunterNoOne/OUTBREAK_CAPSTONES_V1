# SWP490 · CAPSTONE PROJECT · REVIEW 2 · BM02
## SRS/SDD Self-Review Report – Review 2

> **Form BM02.** Run the standard prompt on the proposed final registration form and the repository at tag `review-2`. Keep every finding exactly as produced by the AI; add only the Team response column. Export to PDF.  
> **File name:** `SWP490_SU26SE490_R2_SelfReview.pdf`

---

### 1. Run Information

| Parameter | Value |
| :--- | :--- |
| **Project code** | SU26SE490 |
| **Project name** | OUTBREAK – Asymmetrical Multiplayer Horror-Survival Game |
| **Team** | Lê Đức Triệu, Nguyễn Anh Khoa |
| **Supervisor** | ThS. Đào Quốc Tuấn |
| **AI tool and model** | Google Antigravity Coding Assistant (Gemini 3.8 Flash High) |
| **Run date** | 04/11/2026 |
| **Repository tag / commit** | tag review-2 (Commit: `dba2285d90ea2d5c9a60f437dd6e528b3cd6e43b`) |
| **Registration form version used** | Proposed Final Version 2.0 (`Docs/OUTBREAK_Capstone_Project_Register_Updated_V1.md`) |
| **Version** | 2.0 |
| **Date** | 04/11/2026 |

---

### 2. Standard Prompt

*Use this prompt without modification.*

```text
You are reviewing the SRS and SDD of a software capstone project against its registration form and source code. Report only; do not change any file.

Inputs: the registration form, SRS, SDD (with diagrams), source code and database script in this repository.

Check:
1. Scope: FRs in the SRS not covered by the registration form, and registration items with no FR.
2. Requirements: FRs without an actor or testable acceptance criteria; NFRs without metric, threshold and measurement method.
3. Data: entities missing from the Logical ERD; ERD entities or attributes missing from the database script, and tables not in the ERD.
4. States: for each main entity, states used in code but missing from its state machine; transitions with no triggering FR; states with no exit.
5. Flows: main business flows in activity diagrams with no implementation or no test.
6. Architecture: components or third-party services in code but not in the architecture diagram, and the reverse.
7. Design vs code: modules, APIs or business rules implemented differently from the SDD.

Output one table: ID | Category | Location | Finding | Severity (High/Medium/Low) | Evidence. Then list the 5 most important findings. If something cannot be verified from the repository, say so; do not guess.
```

---

### 3. Findings and Team Response

*Team response options: Fixed (link to commit) · Kept (reason) · Planned (owner and due date). Do not delete any finding.*

| ID | Category | Location | Finding | Severity | Evidence | Team response |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **SR-01** | Design vs code | Backend API `AdminController.cs` | The item spawn configuration endpoint in code is routed as `GET /api/admin/spawn-config` (under route `api/admin`), which mismatches the SRS Table 4.2 specification of `GET /api/items/spawn-config`. | **High** | `AdminController.cs:147` | **Planned** – Nguyễn Anh Khoa to update the controller attribute to `[HttpGet("/api/items/spawn-config")]` in `AdminController.cs`. Deadline: 06/11/2026. |
| **SR-02** | Data | Firestore `SeedController.cs` & SDD §2.2 | Firestore seed routine (`SeedController.cs`) seeds an independent collection `leaderboard`, whereas the updated Logical ERD and collection specifications in SDD §2.2 officially structure 5 business collections (`users`, `email_otps`, `match_history`, `items_config`, `educational_content`), omitting `leaderboard`. | **High** | `SeedController.cs:49` vs `Report4_Software Design Document §2.2` | **Planned** – Lê Đức Triệu to deprecate the obsolete `SeedLeaderboard()` routine in `SeedController.cs` and align backend models directly with SDD §2.2. Deadline: 06/11/2026. |
| **SR-03** | Architecture | SDD §1.1 System Architecture & Unity Client | While the updated SDD Report 4 §1.1 successfully documented Google Gemini AI and Vivox Voice Chat in the architecture and specifications, the System Architecture high-level diagram visual block still requires an explicit, formalized component node for the Vivox Voice Gateway to be 100% compliant. | **High** | `Report4_Software Design Document §1.1` & `Program.cs:62` | **Planned** – Lê Đức Triệu to export and re-embed the updated architecture diagram graphic with explicit Vivox Voice block in Report 4. Deadline: 05/11/2026. |
| **SR-04** | Scope | `Assets/Script/NPC/` | Legacy prototype scripts for NavMesh autonomous NPCs (`AttackCube_FindingRandomPath.cs`, `NPCCubePatrol.cs`, etc.) remain in `Assets/Script/NPC/`, even though the Registration Form v2.0 and SRS v2.0 explicitly moved AI Guard to Out-of-Scope. | **Medium** | `Assets/Script/NPC/` | **Kept** – Maintained purely as an experimental sandbox / auxiliary environmental obstacle module; excluded from the primary match scene for Defense 1.1 to preserve the 60-tick network budget. |
| **SR-05** | States | `Assets/Script/Game/TaskManager.cs` vs SRS §3.3.4 | Match timer countdown in `TaskManager.cs` was initialized to a default of 25 minutes (`NetworkedMatchTimer = 1500f`), whereas SRS §3.3.4 and the GDD specify a standardized 15-minute (900 seconds) duration. | **Medium** | `Assets/Script/Game/TaskManager.cs:39` | **Fixed** – Corrected match duration to 900 seconds in code and updated the Inspector prefab default in commit `a449066`. |
| **SR-06** | Design vs code | `Assets/Script/Player/PlayerState.cs` vs SRS §5.1 (BR-04) | The purification victory rule (using `item_vaccine_ultra` directly on an Infected at $\le 1.8\text{m}$) has an event stub in code but lacks server-authoritative raycast distance verification on the Host. | **Medium** | `Assets/Script/Player/PlayerState.cs` vs `Report3_SRS §5.1 BR-04` | **Planned** – Lê Đức Triệu to implement strict Host-side raycast distance checks ($\le 1.8\text{m}$) and purification visual cues before Defense 1.1. Deadline: 06/11/2026. |
| **SR-07** | Requirements | SRS §3.2.5 (SCR05 DCA Tactical Console) | Acceptance criteria for DCA CCTV camera feed switching in SRS §3.2.5 lacked an explicit, quantified local client rendering latency threshold. | **Low** | `Report3_Software Requirement Specification §3.2.5` | **Fixed** – Added quantitative threshold: "CCTV camera feed switching delay on the DCA screen must complete within $\le 0.3\text{ seconds}$" into SRS v2.0. |
| **SR-08** | Flows | `Assets/Editor/Tests/` | The automated test suite currently lacks a race condition test simulating 2 Survivors interacting with the Secret Vault keypad concurrently in the same network tick. | **Low** | `Assets/Editor/Tests/` | **Planned** – Nguyễn Anh Khoa to author a concurrency mutex integration test case for `PasswordDoorUI`. Deadline: 06/11/2026. |

---

### 4. Top 5 Findings (as reported by the AI)

| # | Finding ID | Summary |
| :-: | :--- | :--- |
| **1** | **SR-01** | Item spawn configuration API endpoint path mismatch (`/api/admin/spawn-config` in code vs `/api/items/spawn-config` in SRS Table 4.2). |
| **2** | **SR-02** | Discrepancy between seeded Firestore collections in code (`leaderboard`) and the Logical ERD / Collection Specifications in SDD §2.2. |
| **3** | **SR-03** | System Architecture diagram graphic requires an explicit visual component node for Vivox Voice Chat to fully reflect the text specification. |
| **4** | **SR-04** | Residual `Assets/Script/NPC/` codebase exists despite AI Guard NavMesh being reclassified to Out-of-Scope in Registration v2.0. |
| **5** | **SR-05** | Match timer in `TaskManager.cs` was set to 25 minutes (1500s), conflicting with the standardized 15-minute (900s) rule in SRS. |

---

### 5. Summary

| Severity | Total | Fixed | Kept | Planned |
| :--- | :---: | :---: | :---: | :---: |
| **High** | 3 | 0 | 0 | 3 |
| **Medium** | 3 | 1 | 1 | 1 |
| **Low** | 2 | 1 | 0 | 1 |
| **Total** | **8** | **2** | **1** | **5** |

> [!IMPORTANT]
> **Traceability Note:** Every **High** finding marked *Kept* or *Planned* (specifically **SR-01**, **SR-02**, and **SR-03**) is formally documented in **Section 5 (Known Gaps)** of the **BM01 Design Brief** with corresponding owners, action items, and resolution due dates.
