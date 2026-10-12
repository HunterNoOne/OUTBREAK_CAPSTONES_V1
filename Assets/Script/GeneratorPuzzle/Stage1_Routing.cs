using UnityEngine;
using System.Collections.Generic;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class Stage1_Routing : MonoBehaviour
    {
        public static Stage1_Routing Instance { get; private set; }

        [Header("Grid Settings")]
        public int rows = 3;
        public int cols = 3;
        public PipeTile[] allTiles; // Kéo thả các PipeTile vào đây theo thứ tự từ trái sang phải, từ trên xuống dưới.

        [Header("Start and End Points")]
        public int startIndex = 0; // Vị trí ô bắt đầu có điện
        public int endIndex = 8;   // Vị trí ô đích cần dẫn điện tới

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void OnEnable()
        {
            // Reset grid khi mở màn hình
            foreach (var tile in allTiles)
            {
                tile.SetPowered(false);
            }
            CheckNetwork();
        }

        // Hàm này dùng thuật toán DFS/BFS để tìm đường dẫn điện từ Start tới End
        public void CheckNetwork()
        {
            // Bước 1: Reset toàn bộ màu điện
            foreach (var tile in allTiles)
            {
                tile.SetPowered(false);
            }

            // Bước 2: Bắt đầu truyền điện từ ô Start
            Queue<int> queue = new Queue<int>();
            HashSet<int> visited = new HashSet<int>();

            queue.Enqueue(startIndex);
            visited.Add(startIndex);
            allTiles[startIndex].SetPowered(true);

            bool isSolved = false;

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                PipeTile currentTile = allTiles[current];

                if (current == endIndex)
                {
                    isSolved = true;
                    // Không break ở đây vì vẫn muốn tô màu những ống nhánh
                }

                int row = current / cols;
                int col = current % cols;

                // Kiểm tra Up
                if (currentTile.exitUp && row > 0)
                {
                    int neighbor = current - cols;
                    if (!visited.Contains(neighbor) && allTiles[neighbor].exitDown)
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                        allTiles[neighbor].SetPowered(true);
                    }
                }
                // Kiểm tra Down
                if (currentTile.exitDown && row < rows - 1)
                {
                    int neighbor = current + cols;
                    if (!visited.Contains(neighbor) && allTiles[neighbor].exitUp)
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                        allTiles[neighbor].SetPowered(true);
                    }
                }
                // Kiểm tra Right
                if (currentTile.exitRight && col < cols - 1)
                {
                    int neighbor = current + 1;
                    if (!visited.Contains(neighbor) && allTiles[neighbor].exitLeft)
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                        allTiles[neighbor].SetPowered(true);
                    }
                }
                // Kiểm tra Left
                if (currentTile.exitLeft && col > 0)
                {
                    int neighbor = current - 1;
                    if (!visited.Contains(neighbor) && allTiles[neighbor].exitRight)
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                        allTiles[neighbor].SetPowered(true);
                    }
                }
            }

            // Bước 3: Nếu đích đến có điện -> Hoàn thành vòng 1
            if (isSolved)
            {
                Debug.Log("Vòng 1 - Nối Ống: THÀNH CÔNG!");
                // Gọi Manager chuyển vòng sau 1 giây
                Invoke(nameof(WinStage), 1.0f);
            }
        }

        private void WinStage()
        {
            GeneratorPuzzleManager.Instance.CompleteCurrentStage();
        }
    }
}
