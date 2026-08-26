using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor
{
    public static class MapEditorTools
    {
        [MenuItem("OUTBREAK/1. Setup Map Spawn Points (Scene Hiện Tại)", false, 10)]
        public static void SetupMapSpawnPoints()
        {
            // 1. Ensure MapSpawnManager exists in the scene
            MapSpawnManager spawnManager = Object.FindAnyObjectByType<MapSpawnManager>();
            if (spawnManager == null)
            {
                GameObject managerObj = new GameObject("[MapSpawnManager]");
                spawnManager = managerObj.AddComponent<MapSpawnManager>();
                Undo.RegisterCreatedObjectUndo(managerObj, "Create MapSpawnManager");
            }

            // 2. Create Parent Container for Spawns if not exists
            GameObject spawnContainer = GameObject.Find("RoleSpawnPoints");
            if (spawnContainer == null)
            {
                spawnContainer = new GameObject("RoleSpawnPoints");
                Undo.RegisterCreatedObjectUndo(spawnContainer, "Create RoleSpawnPoints Container");
            }

            // 3. Create Default Spawn Points for DCA, Infected, Survivor if missing
            CreateRoleSpawnPointIfMissing(spawnContainer.transform, PlayerRole.DCA, new Vector3(0f, 0.5f, 40f), Color.blue);
            CreateRoleSpawnPointIfMissing(spawnContainer.transform, PlayerRole.Infected, new Vector3(-40f, 0.5f, -40f), Color.red);
            CreateRoleSpawnPointIfMissing(spawnContainer.transform, PlayerRole.Survivor, new Vector3(40f, 0.5f, -40f), Color.green);

            spawnManager.CollectSpawnPoints();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã thiết lập xong hệ thống Spawn Points cho Scene! Bạn có thể tự do kéo thả các GameObject trong 'RoleSpawnPoints' trong Scene View.</color>");
            Selection.activeGameObject = spawnContainer;
        }

        private static void CreateRoleSpawnPointIfMissing(Transform parent, PlayerRole role, Vector3 defaultPos, Color color)
        {
            // Look for existing point
            RoleSpawnPoint[] points = Object.FindObjectsByType<RoleSpawnPoint>(FindObjectsSortMode.None);
            foreach (var pt in points)

            {
                if (pt.TargetRole == role)
                    return; // Already exists
            }

            GameObject spawnObj = new GameObject($"SpawnPoint_{role}");
            spawnObj.transform.SetParent(parent);
            spawnObj.transform.position = defaultPos;

            RoleSpawnPoint pointComp = spawnObj.AddComponent<RoleSpawnPoint>();
            pointComp.TargetRole = role;

            Undo.RegisterCreatedObjectUndo(spawnObj, $"Create SpawnPoint_{role}");
        }
    }
}
