# Unity UI Layout, Visual Polish & Scene-Appropriate Icons

When creating or modifying any Unity UI (Editor UIBuilders, Prefabs, or Scene Canvases) in `OUTBREAK_CAPSTONES_V1`:

1. **Inspect Existing Scene Layout First (No Overlapping):**
   - Before placing a new button, HUD element, or modal, inspect existing UI elements and anchors in the target scene/prefab (e.g., Lobby top bar, UserProfileHUD, RoomActions) so new controls sit cleanly alongside existing groups and never overlap.
   - Use Unity Layout Groups (`HorizontalLayoutGroup`, `VerticalLayoutGroup`, `GridLayoutGroup`) with consistent padding, spacing, and safe-area margins instead of arbitrary magic pixel offsets wherever appropriate.

2. **Visual Consistency & Polish:**
   - Match the target scene's existing visual theme (dark tactical/sci-fi medical palette, panel borders/outlines, button states, rounded sprites if present, and existing TMP font assets).
   - Maintain clear visual hierarchy: distinct header, body, KPI/summary cards, and primary/secondary action buttons with readable contrast.

3. **Scene-Appropriate Icons:**
   - Pair key buttons, headers, and status indicators with crisp, scene-appropriate icons/sprites from the project's existing UI icon assets (avoid raw text-only rectangles or mismatched emoji/placeholder art).
   - Keep icon sizing, alignment, and tinting consistent with neighboring controls in the same scene.

4. **English-Only In-Game UI Text:**
   - Write all Unity in-game UI copy (headers, button labels, KPI cards, status messages, empty states, and tooltips) in concise, natural **English** to match the rest of the game UI (`MULTIPLAYER LOBBY`, `SYSTEM SETTINGS`, etc.).
   - Never mix Vietnamese strings into Unity UI components or Editor UIBuilder layouts unless explicitly requested.

5. **Project Fonts & `Modal_Settings_V2` Neon Glass Style:**
   - Always assign the exact TMP font used by `Modal_Settings_V2` (`SYSTEM SETTINGS`) instead of `LiberationSans SDF`:
     - Primary UI Font (Headers, Tabs, KPIs, Buttons): `Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset`.
     - Vietnamese Body/Content Font (quiz questions/answers): `Assets/Fonts/Nunito-VariableFont_wght SDF.asset`.
   - Mirror `Modal_Settings_V2`'s 9-sliced neon glass hierarchy (`Image.Type.Sliced`) using `Assets/Resources/UI/`:
     - Modal frame (`Card_Frame`): `spr_panel_glass_neon.png` over a dark `Card_Backdrop` + thin cyan `Divider_Top`.
     - Primary/cyan pill buttons & active tabs: `spr_panel_slot_cyan.png`
     - Secondary buttons & content cards: `spr_panel_slot_slate.png`
     - Highlight/CTA pill buttons: `spr_panel_slot_orange.png`
