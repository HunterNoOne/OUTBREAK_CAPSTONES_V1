using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>
    /// MG4 – Thuật toán sinh đề và giải BFS cho Máy Tổng Hợp Vaccine (lấy cảm hứng từ RE3 Remake):
    /// - Bước 1: Đong dung dịch 3 lọ A, B, C (không vạch chia) bằng BFS.
    /// - Bước 3: Điều nhiệt 3 khoang (HIGH / MID / LOW) về đúng (50, 50, 50) trong biên [0, 80] bằng BFS.
    /// </summary>
    public static class VaccineSynthesisPuzzle
    {
        public const int ThermalTarget = 50;
        public const int ThermalMinBound = 0;
        public const int ThermalMaxBound = 80;
        public const int MaxThermalSearchDepth = 9;

        public struct VialStep
        {
            public int From; // 0 = A, 1 = B, 2 = C
            public int To;   // 0 = A, 1 = B, 2 = C
            public int AfterA;
            public int AfterB;
            public int AfterC;
        }

        public struct VialPuzzleConfig
        {
            public int CapA;
            public int CapB;
            public int CapC;
            public int TargetC;
            public int MinSteps;
            public int MaxMoves;
            public List<VialStep> OptimalPath;
        }

        public struct ThermalPreset
        {
            public Vector3Int High;
            public Vector3Int Mid;
            public Vector3Int Low;

            public ThermalPreset(Vector3Int high, Vector3Int mid, Vector3Int low)
            {
                High = high;
                Mid = mid;
                Low = low;
            }
        }

        public struct ThermalSolution
        {
            public bool Solvable;
            public int MinSteps;
            public int HighPresses;
            public int MidPresses;
            public int LowPresses;
            public List<int> ButtonSequence; // 0 = HIGH, 1 = MID, 2 = LOW
        }

        public struct ThermalPuzzleConfig
        {
            public Vector3Int HighVec;
            public Vector3Int MidVec;
            public Vector3Int LowVec;
            public Vector3Int StartTemp;
            public int MinSteps;
            public int MaxMoves;
            public ThermalSolution Solution;
        }

        // Các bộ nút có định thức != 0, ưu tiên bộ chuẩn trong tài liệu thiết kế MG4
        private static readonly ThermalPreset[] ThermalPresets =
        {
            new ThermalPreset(new Vector3Int(10, 6, 3), new Vector3Int(4, 8, -2), new Vector3Int(-3, -2, 7)), // det = 408 (Chuẩn MG4)
            new ThermalPreset(new Vector3Int(9, 5, 2), new Vector3Int(3, 8, -2), new Vector3Int(-3, -2, 7)),  // det = 389
            new ThermalPreset(new Vector3Int(10, 5, 3), new Vector3Int(3, 9, -2), new Vector3Int(-4, -2, 6)), // det = 414
            new ThermalPreset(new Vector3Int(8, 6, 2), new Vector3Int(4, 7, -3), new Vector3Int(-2, -3, 7))   // det = 316
        };

        public static string VialName(int index)
        {
            return index switch
            {
                0 => "A",
                1 => "B",
                2 => "C",
                _ => "?"
            };
        }

        public static string FormatSigned(int value) => value >= 0 ? $"+{value}" : value.ToString();

        public static string FormatVector(Vector3Int v) => $"{FormatSigned(v.x)} / {FormatSigned(v.y)} / {FormatSigned(v.z)}";

        /// <summary>
        /// Thực hiện rót từ lọ sourceIndex sang targetIndex. Trả về lượng ml thực tế đã rót.
        /// </summary>
        public static int Pour(
            int capA, int capB, int capC,
            ref int a, ref int b, ref int c,
            int sourceIndex, int targetIndex)
        {
            if (sourceIndex == targetIndex || sourceIndex < 0 || sourceIndex > 2 || targetIndex < 0 || targetIndex > 2)
                return 0;

            int[] cur = { a, b, c };
            int[] cap = { capA, capB, capC };

            int amount = Mathf.Min(cur[sourceIndex], cap[targetIndex] - cur[targetIndex]);
            if (amount <= 0) return 0;

            cur[sourceIndex] -= amount;
            cur[targetIndex] += amount;
            a = cur[0];
            b = cur[1];
            c = cur[2];
            return amount;
        }

        /// <summary>
        /// Giải bài toán đong dung dịch bằng BFS, trả về số bước ít nhất để lọ C đạt đúng targetC.
        /// </summary>
        public static bool SolveVial(
            int capA, int capB, int capC,
            int startA, int startB, int startC,
            int targetC,
            out List<VialStep> shortestPath)
        {
            shortestPath = new List<VialStep>();
            if (startC == targetC) return true;

            int startKey = PackVialState(startA, startB, startC);
            var queue = new Queue<(int a, int b, int c)>();
            var visited = new HashSet<int> { startKey };
            var parent = new Dictionary<int, (int prevKey, VialStep step)>();

            queue.Enqueue((startA, startB, startC));

            while (queue.Count > 0)
            {
                var (a, b, c) = queue.Dequeue();
                int curKey = PackVialState(a, b, c);

                for (int i = 0; i < 3; i++)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        if (i == j) continue;
                        int na = a, nb = b, nc = c;
                        int poured = Pour(capA, capB, capC, ref na, ref nb, ref nc, i, j);
                        if (poured <= 0) continue;

                        int nextKey = PackVialState(na, nb, nc);
                        if (!visited.Add(nextKey)) continue;

                        var step = new VialStep
                        {
                            From = i,
                            To = j,
                            AfterA = na,
                            AfterB = nb,
                            AfterC = nc
                        };
                        parent[nextKey] = (curKey, step);

                        if (nc == targetC)
                        {
                            int trace = nextKey;
                            while (trace != startKey && parent.TryGetValue(trace, out var info))
                            {
                                shortestPath.Add(info.step);
                                trace = info.prevKey;
                            }
                            shortestPath.Reverse();
                            return true;
                        }

                        queue.Enqueue((na, nb, nc));
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Sinh cấu hình đong dung dịch ngẫu nhiên mỗi trận:
        /// A in [5,10], B,C in [2,A-1], B != C, target in [1,C-1],
        /// số bước tối ưu trong [4,8].
        /// </summary>
        public static VialPuzzleConfig GenerateVialPuzzle(System.Random rng)
        {
            rng ??= new System.Random(unchecked(Environment.TickCount ^ Guid.NewGuid().GetHashCode()));
            var candidates = new List<VialPuzzleConfig>();

            for (int capA = 5; capA <= 10; capA++)
            {
                for (int capB = 2; capB < capA; capB++)
                {
                    for (int capC = 2; capC < capA; capC++)
                    {
                        if (capB == capC) continue;
                        for (int target = 1; target < capC; target++)
                        {
                            if (SolveVial(capA, capB, capC, capA, 0, 0, target, out List<VialStep> path)
                                && path.Count >= 4 && path.Count <= 8)
                            {
                                candidates.Add(new VialPuzzleConfig
                                {
                                    CapA = capA,
                                    CapB = capB,
                                    CapC = capC,
                                    TargetC = target,
                                    MinSteps = path.Count,
                                    MaxMoves = path.Count + 5,
                                    OptimalPath = path
                                });
                            }
                        }
                    }
                }
            }

            if (candidates.Count > 0)
            {
                // Fisher–Yates rồi chọn — tránh bias nếu Next() bị seed yếu.
                for (int i = candidates.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
                }

                VialPuzzleConfig picked = candidates[rng.Next(candidates.Count)];
                Debug.Log(
                    $"[MG4] Vial puzzle random: A={picked.CapA} B={picked.CapB} C={picked.CapC} " +
                    $"TargetC={picked.TargetC}ml · minSteps={picked.MinSteps} (pool={candidates.Count})");
                return picked;
            }

            // Fallback MG4: A=8, B=3, C=5, cần 4 ml
            SolveVial(8, 3, 5, 8, 0, 0, 4, out List<VialStep> defaultPath);
            return new VialPuzzleConfig
            {
                CapA = 8,
                CapB = 3,
                CapC = 5,
                TargetC = 4,
                MinSteps = defaultPath.Count,
                MaxMoves = defaultPath.Count + 4,
                OptimalPath = defaultPath
            };
        }

        /// <summary>
        /// BFS kiểm tra và tìm đường đi ngắn nhất từ (start1, start2, start3) về (50, 50, 50)
        /// sao cho không bước trung gian nào vượt ra ngoài [0, 80].
        /// </summary>
        public static ThermalSolution SolveThermal(
            Vector3Int start,
            Vector3Int highVec,
            Vector3Int midVec,
            Vector3Int lowVec,
            int maxDepth = MaxThermalSearchDepth)
        {
            var result = new ThermalSolution
            {
                Solvable = false,
                MinSteps = 0,
                HighPresses = 0,
                MidPresses = 0,
                LowPresses = 0,
                ButtonSequence = new List<int>()
            };

            if (!IsWithinThermalBounds(start))
                return result;

            Vector3Int target = new Vector3Int(ThermalTarget, ThermalTarget, ThermalTarget);
            if (start == target)
            {
                result.Solvable = true;
                return result;
            }

            Vector3Int[] deltas = { highVec, midVec, lowVec };
            int startKey = PackThermalState(start.x, start.y, start.z);

            var queue = new Queue<(Vector3Int temp, int depth)>();
            var visited = new HashSet<int> { startKey };
            var parent = new Dictionary<int, (int prevKey, int button)>();

            queue.Enqueue((start, 0));

            while (queue.Count > 0)
            {
                var (cur, depth) = queue.Dequeue();
                if (depth >= maxDepth) continue;

                int curKey = PackThermalState(cur.x, cur.y, cur.z);
                for (int btn = 0; btn < 3; btn++)
                {
                    Vector3Int next = cur + deltas[btn];
                    if (!IsWithinThermalBounds(next)) continue;

                    int nextKey = PackThermalState(next.x, next.y, next.z);
                    if (!visited.Add(nextKey)) continue;

                    parent[nextKey] = (curKey, btn);

                    if (next == target)
                    {
                        var seq = new List<int>();
                        int trace = nextKey;
                        while (trace != startKey && parent.TryGetValue(trace, out var info))
                        {
                            seq.Add(info.button);
                            if (info.button == 0) result.HighPresses++;
                            else if (info.button == 1) result.MidPresses++;
                            else if (info.button == 2) result.LowPresses++;
                            trace = info.prevKey;
                        }
                        seq.Reverse();
                        result.Solvable = true;
                        result.MinSteps = seq.Count;
                        result.ButtonSequence = seq;
                        return result;
                    }

                    queue.Enqueue((next, depth + 1));
                }
            }

            return result;
        }

        public static ThermalPuzzleConfig GenerateThermalPuzzle(System.Random rng)
        {
            ThermalPreset preset = rng != null
                ? ThermalPresets[rng.Next(ThermalPresets.Length)]
                : ThermalPresets[0];

            var candidates = new List<ThermalPuzzleConfig>();
            Vector3Int target = new Vector3Int(ThermalTarget, ThermalTarget, ThermalTarget);

            // Duyệt mọi tổ hợp nghiệm nguyên không âm (h, m, l) với tổng số bước từ 4..6
            for (int h = 1; h <= 3; h++)
            {
                for (int m = 1; m <= 3; m++)
                {
                    for (int l = 1; l <= 4; l++)
                    {
                        int total = h + m + l;
                        if (total < 4 || total > 6) continue;

                        Vector3Int start = target - (preset.High * h + preset.Mid * m + preset.Low * l);
                        if (!IsWithinThermalBounds(start)) continue;

                        ThermalSolution sol = SolveThermal(start, preset.High, preset.Mid, preset.Low);
                        if (sol.Solvable && sol.MinSteps >= 4 && sol.MinSteps <= 6)
                        {
                            candidates.Add(new ThermalPuzzleConfig
                            {
                                HighVec = preset.High,
                                MidVec = preset.Mid,
                                LowVec = preset.Low,
                                StartTemp = start,
                                MinSteps = sol.MinSteps,
                                MaxMoves = sol.MinSteps + 2,
                                Solution = sol
                            });
                        }
                    }
                }
            }

            if (candidates.Count > 0 && rng != null)
                return candidates[rng.Next(candidates.Count)];

            // Fallback chuẩn theo hình thiết kế: Start (45, 42, 28), HIGH (+10,+6,+3), MID (+4,+8,-2), LOW (-3,-2,+7)
            Vector3Int defaultHigh = new Vector3Int(10, 6, 3);
            Vector3Int defaultMid = new Vector3Int(4, 8, -2);
            Vector3Int defaultLow = new Vector3Int(-3, -2, 7);
            Vector3Int defaultStart = new Vector3Int(45, 42, 28);
            ThermalSolution defaultSol = SolveThermal(defaultStart, defaultHigh, defaultMid, defaultLow);

            return new ThermalPuzzleConfig
            {
                HighVec = defaultHigh,
                MidVec = defaultMid,
                LowVec = defaultLow,
                StartTemp = defaultStart,
                MinSteps = defaultSol.MinSteps,
                MaxMoves = defaultSol.MinSteps + 2,
                Solution = defaultSol
            };
        }

        /// <summary>
        /// Khi Infected phá máy: ưu tiên cộng +5 vào 1 khoang nếu còn giải được,
        /// hoặc lùi 1 vector điều nhiệt hợp lệ để tăng độ khó mà vẫn đảm bảo 100% giải được bằng BFS.
        /// </summary>
        public static bool TryComputeSabotagedThermalState(
            Vector3Int currentTemp,
            Vector3Int highVec,
            Vector3Int midVec,
            Vector3Int lowVec,
            System.Random rng,
            out Vector3Int newTemp,
            out ThermalSolution newSolution,
            out string sabotageDescription)
        {
            // 1. Thử cộng +5 vào 1 khoang và kiểm tra BFS
            int[] chambers = { 0, 1, 2 };
            if (rng != null)
            {
                for (int i = 0; i < chambers.Length; i++)
                {
                    int swap = rng.Next(i, chambers.Length);
                    (chambers[i], chambers[swap]) = (chambers[swap], chambers[i]);
                }
            }

            foreach (int chamber in chambers)
            {
                Vector3Int plusFive = currentTemp;
                if (chamber == 0) plusFive.x += 5;
                else if (chamber == 1) plusFive.y += 5;
                else plusFive.z += 5;

                if (IsWithinThermalBounds(plusFive))
                {
                    ThermalSolution sol = SolveThermal(plusFive, highVec, midVec, lowVec);
                    if (sol.Solvable)
                    {
                        newTemp = plusFive;
                        newSolution = sol;
                        sabotageDescription = $"Infected sabotaged station: +5°C to Chamber {chamber + 1}!";
                        return true;
                    }
                }
            }

            // 2. Nếu +5 đơn lẻ nằm ngoài lưới nghiệm nguyên của bộ nút hiện tại,
            // dịch lùi 1 vector nút để nhiệt độ nhảy lệch (ví dụ -LOW làm tăng nhiệt Khoang 1 & 2)
            // và đảm bảo 100% còn giải được trong biên [0, 80].
            Vector3Int[] inverseButtons = { -lowVec, -midVec, -highVec };
            foreach (Vector3Int shift in inverseButtons)
            {
                Vector3Int shifted = currentTemp + shift;
                if (!IsWithinThermalBounds(shifted)) continue;

                ThermalSolution sol = SolveThermal(shifted, highVec, midVec, lowVec);
                if (sol.Solvable)
                {
                    newTemp = shifted;
                    newSolution = sol;
                    sabotageDescription = "Infected sabotaged station, offset chamber temperatures!";
                    return true;
                }
            }

            newTemp = currentTemp;
            newSolution = SolveThermal(currentTemp, highVec, midVec, lowVec);
            sabotageDescription = string.Empty;
            return false;
        }

        public static bool IsWithinThermalBounds(Vector3Int t)
        {
            return t.x >= ThermalMinBound && t.x <= ThermalMaxBound
                && t.y >= ThermalMinBound && t.y <= ThermalMaxBound
                && t.z >= ThermalMinBound && t.z <= ThermalMaxBound;
        }

        private static int PackVialState(int a, int b, int c) => (a & 0x1F) | ((b & 0x1F) << 5) | ((c & 0x1F) << 10);

        private static int PackThermalState(int t1, int t2, int t3) => (t1 & 0x7F) | ((t2 & 0x7F) << 7) | ((t3 & 0x7F) << 14);
    }
}
