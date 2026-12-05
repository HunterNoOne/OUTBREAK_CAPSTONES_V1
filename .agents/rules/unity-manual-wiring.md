# Unity Manual Prefab & Scene Wiring Rule

When editing Unity scenes, prefabs, or C# MonoBehaviours in `OUTBREAK_CAPSTONES_V1`:

1. **No Runtime `AddComponent` for Core Subsystems:**
   - Attach components (e.g., `EvacuationHelipadVFX`, UI controllers) manually onto the Prefab or Scene GameObjects and wire `[SerializeField]` references directly in Inspector/YAML.
   - If a required serialized reference is missing at runtime, log a clear `Debug.LogWarning` and degrade safely instead of silently calling `AddComponent<T>()`.

2. **No Runtime Reparenting / Hooking External UI Panels:**
   - Keep each UI screen prefab (e.g., `DCA_TabletScreenCanvas.prefab`, `QuizCanvas.prefab`) 100% self-contained with its own static layout and wired references.
   - Do NOT reparent (`SetParent`) external canvases or panels (such as `TvGridPanel`) from other managers into a UI prefab at runtime.

3. **Respect Author-Placed Scene Hierarchies:**
   - Never auto-attach gameplay/camera scripts (e.g., `SecurityCameraPoint`, `Camera`) onto 3D environment mesh blocks (`LAB3_CCTV_*`) via hardcoded `GameObject.Find(...)` lists.
   - Read scene objects from their designated containers (e.g., `Camerasurye`) or Inspector-assigned arrays.

4. **Endgame Win UI Architecture (Per Capstone Reports 3, 4, 6):**
   - Keep both official Endgame UIs separate: `SurvivorVictoryUI` for Survivor/DCA victory (`ContainmentWin`) and `WinScreenUI` for Infected victory (`OutbreakWin`).
   - Always route victory through `TaskManager.TriggerGameWin()` / `TriggerInfectedWin()` — never call `WinScreenUI.GetOrCreate().Show(...)` directly before `TriggerGameWin()`.
