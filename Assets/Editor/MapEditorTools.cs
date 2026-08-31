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

        [MenuItem("OUTBREAK/2. Auto-Generate Map 1 Greybox (Quarantine Hospital)", false, 20)]
        public static void GenerateMap1Greybox()
        {
            GameObject mapRoot = new GameObject("[Map1_Quarantine_Hospital]");

            // Ground 80x80
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor_80x80";
            floor.transform.SetParent(mapRoot.transform);
            floor.transform.position = new Vector3(40f, 0f, 40f);
            floor.transform.localScale = new Vector3(8f, 1f, 8f);

            // Main Building Z1 (40, 0, 40)
            GameObject mainBldg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mainBldg.name = "Z1_MainHospitalBuilding";
            mainBldg.transform.SetParent(mapRoot.transform);
            mainBldg.transform.position = new Vector3(40f, 2f, 40f);
            mainBldg.transform.localScale = new Vector3(20f, 4f, 20f);

            // Outer Perimeter Walls
            CreateWall(mapRoot.transform, "PerimeterWall_North", new Vector3(40f, 2f, 80f), new Vector3(80f, 4f, 1f));
            CreateWall(mapRoot.transform, "PerimeterWall_South", new Vector3(40f, 2f, 0f), new Vector3(80f, 4f, 1f));
            CreateWall(mapRoot.transform, "PerimeterWall_West", new Vector3(0f, 2f, 40f), new Vector3(1f, 4f, 80f));
            CreateWall(mapRoot.transform, "PerimeterWall_East", new Vector3(80f, 2f, 40f), new Vector3(1f, 4f, 80f));

            // Zone Blocks
            CreateZoneBlock(mapRoot.transform, "Z2_QuarantineTents", new Vector3(15f, 1.5f, 65f), new Vector3(10f, 3f, 10f), Color.yellow);
            CreateZoneBlock(mapRoot.transform, "Z3_AmbulanceBay", new Vector3(65f, 1.5f, 65f), new Vector3(12f, 3f, 8f), Color.cyan);
            CreateZoneBlock(mapRoot.transform, "Z4_PowerSubstationShack", new Vector3(15f, 1.5f, 40f), new Vector3(8f, 3f, 8f), Color.gray);
            CreateZoneBlock(mapRoot.transform, "Z5_WasteProcessing", new Vector3(15f, 1.5f, 15f), new Vector3(10f, 3f, 10f), Color.magenta);
            CreateZoneBlock(mapRoot.transform, "Z6_DCAPost", new Vector3(65f, 2.5f, 40f), new Vector3(8f, 5f, 8f), Color.blue);

            // Setup Spawns
            SetupMapSpawnPoints();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã tự động sinh Greybox Map 1 (Quarantine Hospital 80x80) thành công!</color>");
            Selection.activeGameObject = mapRoot;
        }

        private static void CreateWall(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent);
            wall.transform.position = pos;
            wall.transform.localScale = scale;
        }

        private static void CreateZoneBlock(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent);
            block.transform.position = pos;
            block.transform.localScale = scale;
            Renderer r = block.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null)
            {
                r.sharedMaterial.color = color;
            }
        }
    }
}
