using UnityEngine;
using System.Collections.Generic;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class Stage1_Routing : MonoBehaviour
    {
        public static Stage1_Routing Instance { get; private set; }

        [Header("Grid Settings")]
        public int rows = 5;
        public int cols = 5;
        public PipeTile[] allTiles;

        [Header("Start and End Points")]
        public int startIndex = 0; // Vị trí ô bắt đầu (0: Góc trên bên trái)
        public int endIndex = 24;  // Vị trí ô đích (24: Góc dưới bên phải)

        [Header("Randomization Settings")]
        [Tooltip("Tự động sinh mạng lưới ngẫu nhiên mới mỗi khi bắt đầu minigame")]
        public bool autoRandomizeOnEnable = true;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }
        }

        private void OnEnable()
        {
            ResetPuzzle();
        }

        private void OnDisable()
        {
            CancelInvoke(nameof(WinStage));
        }

        /// <summary>
        /// Khởi tạo và sinh lại mạng lưới ngẫu nhiên mới có lời giải 100%.
        /// </summary>
        public void ResetPuzzle()
        {
            CancelInvoke(nameof(WinStage));
            CollectTilesFromHierarchy();
            GenerateSolvablePuzzle();
        }

        public void CollectTilesFromHierarchy()
        {
            // Luôn tìm kiếm lại danh sách các ô trong Grid_Pipes để đảm bảo chính xác thứ tự
            Transform gridContainer = transform.Find("Grid_Pipes");
            if (gridContainer == null) gridContainer = transform;

            List<PipeTile> list = new List<PipeTile>();
            for (int i = 0; i < gridContainer.childCount; i++)
            {
                PipeTile tile = gridContainer.GetChild(i).GetComponent<PipeTile>();
                if (tile != null) list.Add(tile);
            }

            if (list.Count > 0)
            {
                allTiles = list.ToArray();
            }
            else
            {
                allTiles = GetComponentsInChildren<PipeTile>(true);
            }

            if (allTiles != null && allTiles.Length > 0)
            {
                int count = allTiles.Length;
                int side = Mathf.RoundToInt(Mathf.Sqrt(count));
                if (side * side == count)
                {
                    rows = side;
                    cols = side;
                }
                startIndex = 0;
                endIndex = count - 1;
            }
        }

        /// <summary>
        /// Thuật toán sinh mạng lưới nối ống chuẩn 100%:
        /// - Sinh đường đi thông suốt từ ô 0 tới ô 24.
        /// - Ô Start (0) cố định luôn nối vào ô tiếp theo.
        /// - Ô End (24) cố định luôn đón từ ô trước đó.
        /// - Các ô trung gian bị xáo trộn ngẫu nhiên.
        /// </summary>
        [ContextMenu("Generate Random Puzzle")]
        public void GenerateSolvablePuzzle()
        {
            CollectTilesFromHierarchy();
            if (allTiles == null || allTiles.Length == 0) return;

            int total = allTiles.Length;
            startIndex = 0;
            endIndex = total - 1;

            // Bước 1: Tạo đường đi ngẫu nhiên từ Start đến End
            List<int> solutionPath = GenerateRandomPath(startIndex, endIndex);

            // Bước 2: Tạo ma trận cổng kết nối (0: Up, 1: Right, 2: Down, 3: Left)
            bool[,] exits = new bool[total, 4];

            for (int i = 0; i < solutionPath.Count; i++)
            {
                int curr = solutionPath[i];

                if (i > 0)
                {
                    int prev = solutionPath[i - 1];
                    ConnectAdjacentTiles(exits, curr, prev);
                }

                if (i < solutionPath.Count - 1)
                {
                    int next = solutionPath[i + 1];
                    ConnectAdjacentTiles(exits, curr, next);
                }
            }

            // Gán ngẫu nhiên cho các ô phụ ngoài đường đi
            HashSet<int> pathSet = new HashSet<int>(solutionPath);
            for (int i = 0; i < total; i++)
            {
                if (!pathSet.Contains(i))
                {
                    AssignRandomPipeExits(exits, i);
                }
            }

            // Bước 3: Áp dụng vào từng PipeTile và KHÓA hai đầu
            for (int i = 0; i < total; i++)
            {
                if (allTiles[i] != null)
                {
                    allTiles[i].SetPointType(i == startIndex, i == endIndex);
                    allTiles[i].SetExits(exits[i, 0], exits[i, 1], exits[i, 2], exits[i, 3]);
                }
            }

            // Bước 4: Xáo trộn xoay các ô trung gian (TRỪ ô Start và End)
            for (int i = 0; i < total; i++)
            {
                if (allTiles[i] != null)
                {
                    // Ô Start và End TUYỆT ĐỐI GIỮ NGUYÊN HƯỚNG CHUẨN
                    if (i == startIndex || i == endIndex)
                    {
                        continue;
                    }

                    int turns = Random.Range(1, 4);
                    allTiles[i].RotatePipeTurns(turns);
                }
            }

            // Cập nhật dòng điện
            CheckNetwork();
        }

        private void ConnectAdjacentTiles(bool[,] exits, int a, int b)
        {
            int rowA = a / cols, colA = a % cols;
            int rowB = b / cols, colB = b % cols;

            // rowB == rowA - 1: b ở TRÊN a -> a mở Up (0), b mở Down (2)
            if (rowB == rowA - 1 && colB == colA) { exits[a, 0] = true; exits[b, 2] = true; }
            // colB == colA + 1: b ở PHẢI a -> a mở Right (1), b mở Left (3)
            else if (colB == colA + 1 && rowB == rowA) { exits[a, 1] = true; exits[b, 3] = true; }
            // rowB == rowA + 1: b ở DƯỚI a -> a mở Down (2), b mở Up (0)
            else if (rowB == rowA + 1 && colB == colA) { exits[a, 2] = true; exits[b, 0] = true; }
            // colB == colA - 1: b ở TRÁI a -> a mở Left (3), b mở Right (1)
            else if (colB == colA - 1 && rowB == rowA) { exits[a, 3] = true; exits[b, 1] = true; }
        }

        private void AssignRandomPipeExits(bool[,] exits, int index)
        {
            int type = Random.Range(0, 4);
            switch (type)
            {
                case 0: // Thẳng dọc (|)
                    exits[index, 0] = true; exits[index, 2] = true;
                    break;
                case 1: // Thẳng ngang (-)
                    exits[index, 1] = true; exits[index, 3] = true;
                    break;
                case 2: // Góc vuông (L)
                    exits[index, 0] = true; exits[index, 1] = true;
                    break;
                case 3: // Chữ T (T)
                    exits[index, 1] = true; exits[index, 2] = true; exits[index, 3] = true;
                    break;
            }
        }

        private List<int> GenerateRandomPath(int start, int end)
        {
            for (int attempt = 0; attempt < 100; attempt++)
            {
                List<int> path = new List<int> { start };
                HashSet<int> visited = new HashSet<int> { start };
                int current = start;

                while (current != end)
                {
                    List<int> validNeighbors = GetUnvisitedNeighbors(current, visited);
                    if (validNeighbors.Count == 0) break;

                    validNeighbors.Sort((a, b) =>
                    {
                        int distA = Mathf.Abs(a / cols - end / cols) + Mathf.Abs(a % cols - end % cols);
                        int distB = Mathf.Abs(b / cols - end / cols) + Mathf.Abs(b % cols - end % cols);
                        return distA.CompareTo(distB);
                    });

                    int chosen;
                    if (Random.value < 0.65f || validNeighbors.Count == 1)
                        chosen = validNeighbors[0];
                    else
                        chosen = validNeighbors[Random.Range(0, validNeighbors.Count)];

                    visited.Add(chosen);
                    path.Add(chosen);
                    current = chosen;
                }

                if (current == end) return path;
            }

            // Fallback
            List<int> fallback = new List<int>();
            int r = start / cols, c = start % cols;
            int targetR = end / cols, targetC = end % cols;

            while (c != targetC)
            {
                fallback.Add(r * cols + c);
                c += (targetC > c) ? 1 : -1;
            }
            while (r != targetR)
            {
                fallback.Add(r * cols + c);
                r += (targetR > r) ? 1 : -1;
            }
            fallback.Add(end);
            return fallback;
        }

        private List<int> GetUnvisitedNeighbors(int cell, HashSet<int> visited)
        {
            List<int> neighbors = new List<int>();
            int r = cell / cols;
            int c = cell % cols;

            if (r > 0 && !visited.Contains(cell - cols)) neighbors.Add(cell - cols);
            if (r < rows - 1 && !visited.Contains(cell + cols)) neighbors.Add(cell + cols);
            if (c > 0 && !visited.Contains(cell - 1)) neighbors.Add(cell - 1);
            if (c < cols - 1 && !visited.Contains(cell + 1)) neighbors.Add(cell + 1);

            return neighbors;
        }

        /// <summary>
        /// Thuật toán BFS kiểm tra dòng điện truyền từ ô Start (0)
        /// </summary>
        public void CheckNetwork()
        {
            if (allTiles == null || allTiles.Length == 0) return;

            // Reset toàn bộ màu điện
            for (int i = 0; i < allTiles.Length; i++)
            {
                if (allTiles[i] != null) allTiles[i].SetPowered(false);
            }

            if (startIndex < 0 || startIndex >= allTiles.Length || allTiles[startIndex] == null) return;

            // Bắt đầu truyền từ ô Start
            Queue<int> queue = new Queue<int>();
            HashSet<int> visited = new HashSet<int>();

            queue.Enqueue(startIndex);
            visited.Add(startIndex);
            allTiles[startIndex].SetPowered(true);

            bool isSolved = false;
            int poweredCount = 1;

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                PipeTile currentTile = allTiles[current];
                if (currentTile == null) continue;

                if (current == endIndex)
                {
                    isSolved = true;
                }

                int row = current / cols;
                int col = current % cols;

                // 1. Up (Lên trên: Hàng row - 1)
                if (currentTile.exitUp && row > 0)
                {
                    int neighbor = current - cols;
                    if (!visited.Contains(neighbor) && allTiles[neighbor] != null && allTiles[neighbor].exitDown)
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                        allTiles[neighbor].SetPowered(true);
                        poweredCount++;
                    }
                }

                // 2. Down (Xuống dưới: Hàng row + 1)
                if (currentTile.exitDown && row < rows - 1)
                {
                    int neighbor = current + cols;
                    if (!visited.Contains(neighbor) && allTiles[neighbor] != null && allTiles[neighbor].exitUp)
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                        allTiles[neighbor].SetPowered(true);
                        poweredCount++;
                    }
                }

                // 3. Right (Sang phải: Cột col + 1)
                if (currentTile.exitRight && col < cols - 1)
                {
                    int neighbor = current + 1;
                    if (!visited.Contains(neighbor) && allTiles[neighbor] != null && allTiles[neighbor].exitLeft)
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                        allTiles[neighbor].SetPowered(true);
                        poweredCount++;
                    }
                }

                // 4. Left (Sang trái: Cột col - 1)
                if (currentTile.exitLeft && col > 0)
                {
                    int neighbor = current - 1;
                    if (!visited.Contains(neighbor) && allTiles[neighbor] != null && allTiles[neighbor].exitRight)
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                        allTiles[neighbor].SetPowered(true);
                        poweredCount++;
                    }
                }
            }

            Debug.Log($"[GeneratorPuzzle] Dòng điện đã thắp sáng {poweredCount}/{allTiles.Length} ô. Trúng đích: {isSolved}");

            if (isSolved)
            {
                Debug.Log("<color=green><b>[GeneratorPuzzle]</b> VÒNG 1 THÀNH CÔNG! ĐÃ NỐI THÔNG DÒNG ĐIỆN TỚI ĐÍCH!</color>");
                CancelInvoke(nameof(WinStage));
                Invoke(nameof(WinStage), 1.0f);
            }
        }

        private void WinStage()
        {
            GeneratorPuzzleManager.Instance?.CompleteCurrentStage();
        }
    }
}
