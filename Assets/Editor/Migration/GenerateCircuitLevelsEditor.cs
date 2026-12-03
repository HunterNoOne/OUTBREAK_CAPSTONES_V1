using System;
using System.Collections.Generic;
using Outbreak.CircuitMinigame;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OUTBREAK.EditorTools
{
    public static class GenerateCircuitLevelsEditor
    {
        private const string OutputFolder = "Assets/Prefab/Level Data";
        private const int FixedBoardRows = 4;
        private const int FixedBoardCols = 4;
        private const int MaxTraySlots = 6;

        private sealed class PathSpec
        {
            public string FileName;
            public string LevelTitle;
            public string Description;
            public int SourceVoltage;
            public int TargetVoltage;
            public int MaxSafeVoltage = 50;
            public (int r, int c)[] Path;
            public Dictionary<int, int> PathVoltageDeltas = new Dictionary<int, int>();
            public HashSet<int> TrayPathSteps = new HashSet<int>();
            public Dictionary<int, CellType> OverridePathTypes = new Dictionary<int, CellType>();
            public List<(int r, int c, CellType type, int rot, int delta)> DecoyCells = new List<(int, int, CellType, int, int)>();
            public List<CircuitPieceInventoryItem> ExtraTrayPieces = new List<CircuitPieceInventoryItem>();
        }

        [MenuItem("Tools/OUTBREAK/Generate 15 Extra Circuit Levels")]
        public static void Generate15Levels()
        {
            EnsureFolderExists(OutputFolder);

            List<PathSpec> specs = BuildLevelSpecs();
            var generatedAssets = new List<CircuitLevelData>();
            int createdCount = 0;
            int updatedCount = 0;

            foreach (PathSpec spec in specs)
            {
                string assetPath = $"{OutputFolder}/{spec.FileName}.asset";
                CircuitLevelData asset = AssetDatabase.LoadAssetAtPath<CircuitLevelData>(assetPath);
                bool isNew = asset == null;

                if (isNew)
                    asset = ScriptableObject.CreateInstance<CircuitLevelData>();

                if (!PopulateAndVerify(asset, spec, out string error))
                {
                    Debug.LogError($"[GenerateCircuitLevels] Verification FAILED for {spec.FileName}: {error}");
                    if (isNew) UnityEngine.Object.DestroyImmediate(asset);
                    continue;
                }

                if (isNew)
                {
                    AssetDatabase.CreateAsset(asset, assetPath);
                    createdCount++;
                }
                else
                {
                    EditorUtility.SetDirty(asset);
                    updatedCount++;
                }

                generatedAssets.Add(asset);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int scenesUpdated = 0;
            int poolEntriesAdded = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;

                bool sceneDirty = false;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (var interactable in root.GetComponentsInChildren<SecondaryRegulatorCircuitInteractable>(true))
                    {
                        int added = AppendMissingLevelsToPool(interactable, generatedAssets);
                        if (added > 0)
                        {
                            poolEntriesAdded += added;
                            sceneDirty = true;
                        }
                    }
                }

                if (sceneDirty)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    scenesUpdated++;
                }
            }

            Debug.Log($"[GenerateCircuitLevels] Complete! Created: {createdCount}, Updated: {updatedCount}, Verified: {generatedAssets.Count}/15. Open Scenes updated: {scenesUpdated} (+{poolEntriesAdded} levelPool entries).");
        }

        private static bool PopulateAndVerify(CircuitLevelData asset, PathSpec spec, out string error)
        {
            error = string.Empty;
            int rows = FixedBoardRows;
            int cols = FixedBoardCols;
            var path = spec.Path;

            if (path == null || path.Length < 3)
            {
                error = "Path must have at least 3 cells.";
                return false;
            }

            for (int i = 0; i < path.Length; i++)
            {
                if (path[i].r < 0 || path[i].r >= rows || path[i].c < 0 || path[i].c >= cols)
                {
                    error = $"Path step {i} ({path[i].r},{path[i].c}) is out of 4x4 bounds.";
                    return false;
                }
            }

            asset.levelId = spec.FileName;
            asset.levelTitle = spec.LevelTitle;
            asset.description = spec.Description;
            asset.rows = rows;
            asset.cols = cols;
            asset.sourceVoltage = spec.SourceVoltage;
            asset.targetVoltage = spec.TargetVoltage;
            asset.maxSafeVoltage = spec.MaxSafeVoltage;
            asset.sourceIndex = path[0].r * cols + path[0].c;
            asset.targetIndex = path[path.Length - 1].r * cols + path[path.Length - 1].c;
            asset.sourcePortDirection = DirectionBetween(path[0], path[1]);
            asset.targetPortDirection = DirectionBetween(path[path.Length - 1], path[path.Length - 2]);
            asset.cells.Clear();
            asset.pieceInventory.Clear();

            var usedIndices = new HashSet<int> { asset.sourceIndex, asset.targetIndex };
            var solvedPlacements = new List<(int index, CellType type, int solvedRot, int delta)>();
            var trayCounts = new Dictionary<(CellType type, int delta), int>();

            for (int i = 1; i < path.Length - 1; i++)
            {
                int idx = path[i].r * cols + path[i].c;
                if (!usedIndices.Add(idx))
                {
                    error = $"Duplicate cell in path at step {i} ({path[i].r},{path[i].c}).";
                    return false;
                }

                CircuitDirection inDir = DirectionBetween(path[i], path[i - 1]);
                CircuitDirection outDir = DirectionBetween(path[i], path[i + 1]);
                bool isStraight = ((int)inDir + 2) % 4 == (int)outDir;

                int delta = spec.PathVoltageDeltas.TryGetValue(i, out int d) ? d : 0;
                CellType cellType;
                if (delta != 0)
                {
                    if (!isStraight)
                    {
                        error = $"VoltageModifier at step {i} must be on a straight segment.";
                        return false;
                    }
                    cellType = CellType.VoltageModifier;
                }
                else if (spec.OverridePathTypes.TryGetValue(i, out CellType overrideType))
                {
                    cellType = overrideType;
                }
                else
                {
                    cellType = isStraight ? CellType.Straight : CellType.Corner;
                }

                int solvedRot = FindRotationConnecting(cellType, inDir, outDir);
                if (solvedRot < 0)
                {
                    error = $"No valid rotation for {cellType} connecting {inDir} and {outDir} at step {i}.";
                    return false;
                }

                solvedPlacements.Add((idx, cellType, solvedRot, delta));

                if (spec.TrayPathSteps.Contains(i))
                {
                    var key = (cellType, delta);
                    trayCounts[key] = trayCounts.TryGetValue(key, out int c) ? c + 1 : 1;
                }
                else
                {
                    // Straight & VoltageModifier have 180-degree symmetry, so +2 stays aligned; always offset by +1.
                    int scramble = (cellType == CellType.Straight || cellType == CellType.VoltageModifier)
                        ? 1
                        : (i % 3) + 1;
                    int initialRot = (solvedRot + scramble) % 4;
                    asset.cells.Add(new CircuitCellConfig(idx, cellType, initialRot, rotatable: true, delta: delta));
                }
            }

            foreach (var decoy in spec.DecoyCells)
            {
                int idx = decoy.r * cols + decoy.c;
                if (decoy.r < 0 || decoy.r >= rows || decoy.c < 0 || decoy.c >= cols || usedIndices.Contains(idx))
                    continue;
                usedIndices.Add(idx);
                asset.cells.Add(new CircuitCellConfig(idx, decoy.type, decoy.rot & 3, rotatable: decoy.type != CellType.Empty, delta: decoy.delta));
            }

            foreach (var extra in spec.ExtraTrayPieces)
            {
                var key = (extra.pieceType, extra.voltageDelta);
                trayCounts[key] = trayCounts.TryGetValue(key, out int c) ? c + extra.count : extra.count;
            }

            foreach (var kvp in trayCounts)
            {
                asset.pieceInventory.Add(new CircuitPieceInventoryItem(kvp.Key.type, kvp.Value, kvp.Key.delta));
            }

            if (asset.pieceInventory.Count > MaxTraySlots)
            {
                error = $"Piece inventory has {asset.pieceInventory.Count} distinct entries, exceeding the {MaxTraySlots} UI tray slots.";
                return false;
            }

            if (!asset.ValidateLevel(out error)) return false;

            // Verify initial state is neither already solved nor immediately overloaded.
            var testGrid = new CircuitGrid(rows, cols);
            asset.PopulateGrid(testGrid);
            var initialResult = CircuitConnectivitySolver.EvaluateCircuit(
                testGrid, asset.sourceIndex, asset.targetIndex,
                asset.sourceVoltage, asset.targetVoltage, asset.maxSafeVoltage);

            if (initialResult.IsSuccess)
            {
                error = "Initial board state is already solved before player input.";
                return false;
            }

            if (initialResult.State == CircuitState.Overloaded)
            {
                error = $"Initial board state is immediately overloaded ({initialResult.CurrentVoltage}V > {asset.maxSafeVoltage}V).";
                return false;
            }

            // Verify 100% solvability using CircuitConnectivitySolver.
            foreach (var step in solvedPlacements)
            {
                byte basePorts = CircuitBitmask.GetDefaultBasePorts(step.type);
                testGrid.SetCell(step.index, new CircuitCellData(step.type, basePorts, step.solvedRot, true, step.delta));
            }

            var solvedResult = CircuitConnectivitySolver.EvaluateCircuit(
                testGrid, asset.sourceIndex, asset.targetIndex,
                asset.sourceVoltage, asset.targetVoltage, asset.maxSafeVoltage);

            if (!solvedResult.IsSuccess)
            {
                error = $"Solver check failed: State={solvedResult.State}, Voltage={solvedResult.CurrentVoltage}V (Expected {asset.targetVoltage}V).";
                return false;
            }

            return true;
        }

        private static CircuitDirection DirectionBetween((int r, int c) from, (int r, int c) to)
        {
            int dr = to.r - from.r;
            int dc = to.c - from.c;
            if (dr == -1 && dc == 0) return CircuitDirection.Up;
            if (dr == 0 && dc == 1) return CircuitDirection.Right;
            if (dr == 1 && dc == 0) return CircuitDirection.Down;
            if (dr == 0 && dc == -1) return CircuitDirection.Left;
            throw new InvalidOperationException($"Non-adjacent path cells: ({from.r},{from.c}) -> ({to.r},{to.c})");
        }

        private static int FindRotationConnecting(CellType type, CircuitDirection dirA, CircuitDirection dirB)
        {
            byte basePorts = CircuitBitmask.GetDefaultBasePorts(type);
            for (int rot = 0; rot < 4; rot++)
            {
                byte rotated = CircuitBitmask.RotateSteps(basePorts, rot);
                if (CircuitBitmask.HasPort(rotated, (int)dirA) && CircuitBitmask.HasPort(rotated, (int)dirB))
                    return rot;
            }
            return -1;
        }

        private static int AppendMissingLevelsToPool(SecondaryRegulatorCircuitInteractable interactable, List<CircuitLevelData> assets)
        {
            var so = new SerializedObject(interactable);
            so.Update();

            SerializedProperty poolProp = so.FindProperty("levelPool");
            if (poolProp == null) return 0;

            var existing = new HashSet<UnityEngine.Object>();
            for (int i = 0; i < poolProp.arraySize; i++)
            {
                var obj = poolProp.GetArrayElementAtIndex(i).objectReferenceValue;
                if (obj != null) existing.Add(obj);
            }

            int added = 0;
            foreach (var asset in assets)
            {
                if (asset == null || existing.Contains(asset)) continue;
                int newIdx = poolProp.arraySize;
                poolProp.InsertArrayElementAtIndex(newIdx);
                poolProp.GetArrayElementAtIndex(newIdx).objectReferenceValue = asset;
                existing.Add(asset);
                added++;
            }

            if (added > 0)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(interactable);
            }
            return added;
        }

        private static void EnsureFolderExists(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static List<PathSpec> BuildLevelSpecs()
        {
            return new List<PathSpec>
            {
                // Level 06 (4x4): 24V -> 14V (-6V, -4V)
                new PathSpec
                {
                    FileName = "Level_06_DualStepDown",
                    LevelTitle = "Level 6: Dual Step-Down (24V -> 14V)",
                    Description = "Route 24V through two step-down nodes (-6V, -4V) to stabilize at 14V.",
                    SourceVoltage = 24, TargetVoltage = 14,
                    Path = new[] { (0,0), (0,1), (0,2), (1,2), (2,2), (2,3), (3,3) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 1, -6 }, { 3, -4 } },
                    TrayPathSteps = new HashSet<int> { 2, 5 },
                    DecoyCells = { (1,0, CellType.Corner, 1, 0), (1,1, CellType.VoltageModifier, 0, 5), (3,1, CellType.Straight, 1, 0), (3,2, CellType.Corner, 2, 0) }
                },

                // Level 07 (4x4): 18V -> 12V (-6V) with Cross & TJunction
                new PathSpec
                {
                    FileName = "Level_07_CrossJunction",
                    LevelTitle = "Level 7: Cross Junction (18V -> 12V)",
                    Description = "Use junction switches to steer 18V through the -6V reducer without shorting.",
                    SourceVoltage = 18, TargetVoltage = 12,
                    Path = new[] { (1,0), (1,1), (2,1), (2,2), (2,3), (3,3) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 3, -6 } },
                    OverridePathTypes = new Dictionary<int, CellType> { { 1, CellType.TJunction }, { 2, CellType.Cross } },
                    TrayPathSteps = new HashSet<int> { 3 },
                    DecoyCells = { (0,1, CellType.Straight, 0, 0), (0,2, CellType.VoltageModifier, 1, 8), (3,0, CellType.Corner, 0, 0), (3,1, CellType.Straight, 1, 0) },
                    ExtraTrayPieces = { new CircuitPieceInventoryItem(CellType.Corner, 1) }
                },

                // Level 08 (4x4): 10V -> 18V (+5V, +3V)
                new PathSpec
                {
                    FileName = "Level_08_VoltageBoost",
                    LevelTitle = "Level 8: Voltage Boost (10V -> 18V)",
                    Description = "Boost weak 10V supply using +5V and +3V amplifiers to reach 18V.",
                    SourceVoltage = 10, TargetVoltage = 18,
                    Path = new[] { (3,0), (2,0), (1,0), (1,1), (1,2), (0,2), (0,3) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 1, 5 }, { 3, 3 } },
                    TrayPathSteps = new HashSet<int> { 1, 3, 5 },
                    DecoyCells = { (2,2, CellType.Corner, 2, 0), (2,3, CellType.Straight, 0, 0), (3,2, CellType.VoltageModifier, 1, -4) },
                    ExtraTrayPieces = { new CircuitPieceInventoryItem(CellType.Straight, 1) }
                },

                // Level 09 (4x4): 20V -> 15V (-5V vs decoy +8V)
                new PathSpec
                {
                    FileName = "Level_09_SplitRoute",
                    LevelTitle = "Level 9: Split Route (20V -> 15V)",
                    Description = "Avoid the decoy booster branch and complete the -5V path to 15V.",
                    SourceVoltage = 20, TargetVoltage = 15,
                    Path = new[] { (0,0), (1,0), (2,0), (3,0), (3,1), (3,2), (2,2), (1,2), (1,3) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 2, -5 } },
                    TrayPathSteps = new HashSet<int> { 4, 6 },
                    DecoyCells = { (0,1, CellType.VoltageModifier, 1, 8), (0,2, CellType.Corner, 3, 0), (2,1, CellType.Cross, 0, 0), (3,3, CellType.Corner, 1, 0) }
                },

                // Level 10 (4x4): 24V -> 12V (-7V, -5V)
                new PathSpec
                {
                    FileName = "Level_10_RelayMatrix",
                    LevelTitle = "Level 10: Relay Matrix (24V -> 12V)",
                    Description = "Navigate the relay matrix to drop 24V down to 12V.",
                    SourceVoltage = 24, TargetVoltage = 12,
                    Path = new[] { (0,0), (0,1), (1,1), (2,1), (2,2), (2,3), (3,3) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 2, -7 }, { 4, -5 } },
                    TrayPathSteps = new HashSet<int> { 3, 4 },
                    DecoyCells = { (0,2, CellType.Straight, 0, 0), (0,3, CellType.Corner, 2, 0), (3,0, CellType.Corner, 0, 0), (3,1, CellType.VoltageModifier, 1, 6) },
                    ExtraTrayPieces = { new CircuitPieceInventoryItem(CellType.Straight, 1) }
                },

                // Level 11 (4x4): 30V -> 20V (-6V, -4V) with overload trap
                new PathSpec
                {
                    FileName = "Level_11_OverloadTrap",
                    LevelTitle = "Level 11: Overload Trap (30V -> 20V)",
                    Description = "Steer clear of the +25V surge node and step 30V down to 20V.",
                    SourceVoltage = 30, TargetVoltage = 20, MaxSafeVoltage = 50,
                    Path = new[] { (0,0), (1,0), (2,0), (2,1), (2,2), (2,3), (3,3) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 1, -6 }, { 3, -4 } },
                    TrayPathSteps = new HashSet<int> { 3, 4, 5 },
                    DecoyCells = { (0,1, CellType.VoltageModifier, 0, 25), (0,2, CellType.Corner, 2, 0), (1,2, CellType.TJunction, 2, 0), (3,1, CellType.Corner, 0, 0) }
                },

                // Level 12 (4x4): 16V -> 22V (+4V, +6V, -4V) serpentine bus
                new PathSpec
                {
                    FileName = "Level_12_SerpentineGrid",
                    LevelTitle = "Level 12: Serpentine Grid (16V -> 22V)",
                    Description = "Thread power through a serpentine bus combining +4V, +6V, and -4V.",
                    SourceVoltage = 16, TargetVoltage = 22,
                    Path = new[] { (0,0), (0,1), (0,2), (0,3), (1,3), (1,2), (1,1), (1,0), (2,0), (3,0), (3,1), (3,2), (3,3) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 1, 4 }, { 5, 6 }, { 8, -4 } },
                    TrayPathSteps = new HashSet<int> { 1, 5, 9 },
                    DecoyCells = { (2,1, CellType.Corner, 1, 0), (2,2, CellType.VoltageModifier, 0, -8), (2,3, CellType.Straight, 0, 0) }
                },

                // Level 13 (4x4): 28V -> 16V (-8V, -4V)
                new PathSpec
                {
                    FileName = "Level_13_LabConduit",
                    LevelTitle = "Level 13: Lab Conduit (28V -> 16V)",
                    Description = "Assemble missing conduit tiles to step 28V down to 16V.",
                    SourceVoltage = 28, TargetVoltage = 16,
                    Path = new[] { (2,0), (1,0), (0,0), (0,1), (0,2), (0,3), (1,3), (2,3) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 1, -8 }, { 4, -4 } },
                    OverridePathTypes = new Dictionary<int, CellType> { { 3, CellType.TJunction } },
                    TrayPathSteps = new HashSet<int> { 1, 2, 4 },
                    DecoyCells = { (2,1, CellType.Straight, 0, 0), (2,2, CellType.VoltageModifier, 0, 10), (3,1, CellType.Corner, 0, 0), (3,2, CellType.Straight, 1, 0) },
                    ExtraTrayPieces = { new CircuitPieceInventoryItem(CellType.Corner, 1) }
                },

                // Level 14 (4x4): 12V -> 21V (+5V, +7V, -3V)
                new PathSpec
                {
                    FileName = "Level_14_BioRegulator",
                    LevelTitle = "Level 14: Bio Regulator (12V -> 21V)",
                    Description = "Balance three voltage stages (+5V, +7V, -3V) across the bio regulator.",
                    SourceVoltage = 12, TargetVoltage = 21,
                    Path = new[] { (3,0), (3,1), (3,2), (2,2), (1,2), (0,2), (0,1), (0,0) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 1, 5 }, { 3, 7 }, { 6, -3 } },
                    OverridePathTypes = new Dictionary<int, CellType> { { 4, CellType.Cross } },
                    TrayPathSteps = new HashSet<int> { 1, 3, 6 },
                    DecoyCells = { (1,0, CellType.Corner, 1, 0), (2,0, CellType.VoltageModifier, 0, -5), (1,3, CellType.Straight, 0, 0), (3,3, CellType.Corner, 3, 0) },
                    ExtraTrayPieces = { new CircuitPieceInventoryItem(CellType.Straight, 1) }
                },

                // Level 15 (4x4): 32V -> 18V (-9V, -5V)
                new PathSpec
                {
                    FileName = "Level_15_PowerLoop",
                    LevelTitle = "Level 15: Power Loop (32V -> 18V)",
                    Description = "Build the power loop from the component tray to step 32V to 18V.",
                    SourceVoltage = 32, TargetVoltage = 18,
                    Path = new[] { (0,3), (0,2), (0,1), (1,1), (2,1), (2,0), (3,0), (3,1), (3,2) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 1, -9 }, { 7, -5 } },
                    TrayPathSteps = new HashSet<int> { 1, 3, 5, 7 },
                    DecoyCells = { (1,0, CellType.Corner, 1, 0), (1,3, CellType.Straight, 0, 0), (2,3, CellType.VoltageModifier, 0, 12), (3,3, CellType.Corner, 2, 0) }
                },

                // Level 16 (4x4): 36V -> 20V (-8V, -5V, -3V)
                new PathSpec
                {
                    FileName = "Level_16_ReactorCore",
                    LevelTitle = "Level 16: Reactor Core (36V -> 20V)",
                    Description = "Step down high-output 36V reactor power through -8V, -5V, and -3V stages.",
                    SourceVoltage = 36, TargetVoltage = 20,
                    Path = new[] { (0,0), (0,1), (0,2), (1,2), (2,2), (3,2), (3,1), (3,0) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 1, -8 }, { 3, -5 }, { 4, -3 } },
                    TrayPathSteps = new HashSet<int> { 1, 3, 4, 6 },
                    DecoyCells = { (1,0, CellType.Straight, 1, 0), (2,0, CellType.VoltageModifier, 1, 9), (1,3, CellType.Corner, 2, 0), (2,3, CellType.Cross, 0, 0) }
                },

                // Level 17 (4x4): 40V -> 25V (-10V, -8V, +3V) with overload trap
                new PathSpec
                {
                    FileName = "Level_17_HighTension",
                    LevelTitle = "Level 17: High Tension (40V -> 25V)",
                    Description = "Tame a 40V high-tension line (-10V, -8V, +3V) without triggering overload.",
                    SourceVoltage = 40, TargetVoltage = 25, MaxSafeVoltage = 50,
                    Path = new[] { (0,0), (1,0), (2,0), (3,0), (3,1), (3,2), (2,2), (1,2), (0,2), (0,3), (1,3), (2,3), (3,3) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 1, -10 }, { 4, -8 }, { 10, 3 } },
                    OverridePathTypes = new Dictionary<int, CellType> { { 6, CellType.TJunction } },
                    TrayPathSteps = new HashSet<int> { 1, 4, 9, 10 },
                    DecoyCells = { (0,1, CellType.VoltageModifier, 0, 15), (1,1, CellType.Corner, 2, 0), (2,1, CellType.Straight, 0, 0) }
                },

                // Level 18 (4x4): 15V -> 27V (+6V, +9V, -3V)
                new PathSpec
                {
                    FileName = "Level_18_CryoConduit",
                    LevelTitle = "Level 18: Cryo Conduit (15V -> 27V)",
                    Description = "Boost 15V across the cryo conduit (+6V, +9V, -3V) to reach 27V.",
                    SourceVoltage = 15, TargetVoltage = 27,
                    Path = new[] { (3,0), (3,1), (3,2), (3,3), (2,3), (1,3), (0,3), (0,2), (0,1), (0,0) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 1, 6 }, { 4, 9 }, { 7, -3 } },
                    TrayPathSteps = new HashSet<int> { 1, 3, 4, 7 },
                    DecoyCells = { (1,0, CellType.Corner, 1, 0), (1,1, CellType.VoltageModifier, 1, -6), (2,1, CellType.Cross, 0, 0), (2,2, CellType.Corner, 3, 0) }
                },

                // Level 19 (4x4): 26V -> 14V (-7V, -9V, +4V)
                new PathSpec
                {
                    FileName = "Level_19_NeuralGrid",
                    LevelTitle = "Level 19: Neural Grid (26V -> 14V)",
                    Description = "Filter out decoy nodes on the neural grid to balance 26V to 14V.",
                    SourceVoltage = 26, TargetVoltage = 14,
                    Path = new[] { (0,3), (0,2), (0,1), (0,0), (1,0), (2,0), (2,1), (2,2), (2,3), (3,3) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 1, -7 }, { 4, -9 }, { 6, 4 } },
                    OverridePathTypes = new Dictionary<int, CellType> { { 2, CellType.Cross } },
                    TrayPathSteps = new HashSet<int> { 1, 4, 5, 6 },
                    DecoyCells = { (1,2, CellType.VoltageModifier, 0, 12), (1,3, CellType.Corner, 3, 0), (3,0, CellType.Corner, 1, 0), (3,1, CellType.Straight, 1, 0) }
                },

                // Level 20 (4x4): 30V -> 15V (-10V, -8V, +6V, -3V)
                new PathSpec
                {
                    FileName = "Level_20_ApexRegulator",
                    LevelTitle = "Level 20: Apex Regulator (30V -> 15V)",
                    Description = "Master calibration: combine four voltage stages (-10V, -8V, +6V, -3V) on a 4x4 matrix.",
                    SourceVoltage = 30, TargetVoltage = 15, MaxSafeVoltage = 50,
                    Path = new[] { (0,0), (0,1), (0,2), (0,3), (1,3), (1,2), (1,1), (1,0), (2,0), (2,1), (2,2), (2,3), (3,3) },
                    PathVoltageDeltas = new Dictionary<int, int> { { 1, -10 }, { 5, -8 }, { 9, 6 }, { 10, -3 } },
                    OverridePathTypes = new Dictionary<int, CellType> { { 2, CellType.TJunction }, { 6, CellType.Cross } },
                    TrayPathSteps = new HashSet<int> { 1, 5, 9, 10 },
                    DecoyCells = { (3,0, CellType.Corner, 1, 0), (3,1, CellType.VoltageModifier, 0, 22), (3,2, CellType.Straight, 0, 0) }
                }
            };
        }
    }
}
