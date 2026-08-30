using UnityEditor;
using UnityEngine;
using Fusion;
using Outbreak.Interaction;

namespace Outbreak.EditorTools
{
    public static class DoorSetupTool
    {
        [MenuItem("Tools/Outbreak/1. Setup Complete DoorTesting Scene", false, 10)]
        public static void SetupDoorTestingScene()
        {
            // 1. Tạo Môi Trường Sàn & Ánh sáng nếu chưa có
            GameObject floor = GameObject.Find("Floor");
            if (floor == null)
            {
                GameObject environment = GameObject.Find("Environment");
                if (environment == null)
                {
                    environment = new GameObject("Environment");
                }

                // Sàn
                floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
                floor.name = "Floor";
                floor.transform.SetParent(environment.transform);
                floor.transform.position = Vector3.zero;
                floor.transform.localScale = new Vector3(3f, 1f, 3f); // 30x30m
            }

            // Đảm bảo sàn dùng BoxCollider có độ dày để CharacterController không bao giờ bị lọt/thụt sàn
            if (floor != null)
            {
                var meshCol = floor.GetComponent<MeshCollider>();
                if (meshCol != null)
                {
                    Object.DestroyImmediate(meshCol);
                }

                var boxCol = floor.GetComponent<BoxCollider>();
                if (boxCol == null)
                {
                    boxCol = floor.AddComponent<BoxCollider>();
                }
                boxCol.size = new Vector3(10f, 1f, 10f);
                boxCol.center = new Vector3(0f, -0.5f, 0f);
            }

            // Directional Light
            if (Object.FindFirstObjectByType<Light>() == null)
            {
                GameObject lightGO = new GameObject("Directional Light");
                Light light = lightGO.AddComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }

            // 2. Tạo Interaction HUD UI
            InteractionUISetup.CreateInteractionHUD();

            // 3. Xóa cửa cũ nếu có và tạo cửa mới
            GameObject oldDoor = GameObject.Find("Door_Interactable");
            if (oldDoor != null)
            {
                Object.DestroyImmediate(oldDoor);
            }

            GameObject newDoor = CreateDoorInScene(new Vector3(0f, 0f, 3f));

            // 4. Tạo hoặc Căn chỉnh Player
            GameObject existingPlayer = GameObject.Find("Player");
            if (existingPlayer == null)
            {
                GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Player.prefab");
                if (playerPrefab != null)
                {
                    GameObject playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                    playerObj.name = "Player";
                    playerObj.transform.position = new Vector3(0f, 1.05f, 0f);
                    playerObj.transform.rotation = Quaternion.identity;
                    Selection.activeGameObject = playerObj;
                    Debug.Log("[DoorSetupTool] Đã đưa Player.prefab vào scene tại vị trí chuẩn (y = 1.05m)!");
                }
                else
                {
                    Debug.LogWarning("[DoorSetupTool] Không tìm thấy Player.prefab tại Assets/Prefab/Player.prefab!");
                }
            }
            else
            {
                // Căn chỉnh Player hiện có không bị lún sàn
                Vector3 p = existingPlayer.transform.position;
                if (p.y < 1.0f)
                {
                    existingPlayer.transform.position = new Vector3(p.x, 1.05f, p.z);
                    Debug.Log("[DoorSetupTool] Đã nâng Player lên vị trí đứng trên sàn (y = 1.05m).");
                }
            }

            Debug.Log("[DoorSetupTool] Đã thiết lập xong toàn bộ Scene DoorTesting! Bạn có thể nhấn Play để điều khiển Player và bấm E mở/đóng cửa.");
        }

        [MenuItem("Tools/Outbreak/2. Create Door in Current Scene", false, 11)]
        public static void CreateDoorMenu()
        {
            Vector3 spawnPos = Vector3.zero;
            Camera sceneCam = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : null;
            if (sceneCam != null)
            {
                spawnPos = sceneCam.transform.position + sceneCam.transform.forward * 4f;
                spawnPos.y = 0f;
            }

            CreateDoorInScene(spawnPos);
        }

        public static GameObject CreateDoorInScene(Vector3 position)
        {
            GameObject doorRoot = new GameObject("Door_Interactable");
            doorRoot.transform.position = position;

            // Load Model Parts
            GameObject frameFBX = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Door/Parts/DoorFrame.fbx");
            GameObject panelFBX = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Door/Parts/DoorPanel.fbx");
            GameObject handleFBX = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Door/Parts/DoorHandle.fbx");

            Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefab/Door/Material and Image/Materials/wood.mat");
            Material metalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefab/Door/Material and Image/Materials/Metal.mat");

            // 1. Khung cửa (DoorFrame)
            GameObject frameObj = null;
            if (frameFBX != null)
            {
                frameObj = (GameObject)PrefabUtility.InstantiatePrefab(frameFBX, doorRoot.transform);
                frameObj.name = "DoorFrame";
                frameObj.transform.localPosition = Vector3.zero;
                frameObj.transform.localRotation = Quaternion.identity;
            }
            else
            {
                frameObj = new GameObject("DoorFrame");
                frameObj.transform.SetParent(doorRoot.transform, false);
            }

            // Gán vật liệu cho khung cửa
            if (woodMat != null && frameObj != null)
            {
                foreach (var rend in frameObj.GetComponentsInChildren<MeshRenderer>(true))
                {
                    rend.material = woodMat;
                }
            }

            // 2. Trục Bản Lề Cửa (DoorHinge) đặt ở mép bên trái của cửa (-0.45, 0, 0)
            GameObject hingeObj = new GameObject("DoorHinge");
            hingeObj.transform.SetParent(doorRoot.transform, false);
            hingeObj.transform.localPosition = new Vector3(-0.45f, 0f, 0f);
            hingeObj.transform.localRotation = Quaternion.identity;

            // 3. Cánh cửa (DoorPanel) gắn làm con của DoorHinge
            GameObject panelObj = null;
            if (panelFBX != null)
            {
                panelObj = (GameObject)PrefabUtility.InstantiatePrefab(panelFBX, hingeObj.transform);
                panelObj.name = "DoorPanel";
                panelObj.transform.localPosition = new Vector3(0.45f, 0f, 0f);
                panelObj.transform.localRotation = Quaternion.identity;
            }
            else
            {
                panelObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                panelObj.name = "DoorPanel";
                panelObj.transform.SetParent(hingeObj.transform, false);
                panelObj.transform.localPosition = new Vector3(0.45f, 1.1f, 0f);
                panelObj.transform.localScale = new Vector3(0.9f, 2.2f, 0.08f);
            }

            // Gán vật liệu cho cánh cửa
            if (woodMat != null && panelObj != null)
            {
                foreach (var rend in panelObj.GetComponentsInChildren<MeshRenderer>(true))
                {
                    rend.material = woodMat;
                }
            }

            // BoxCollider CỨNG trên cánh cửa (xoay cùng cánh cửa để chặn player khi đóng và mở đường khi mở)
            var panelCol = panelObj.GetComponent<BoxCollider>();
            if (panelCol == null)
            {
                panelCol = panelObj.AddComponent<BoxCollider>();
            }
            panelCol.isTrigger = false;
            panelCol.size = new Vector3(0.95f, 2.2f, 0.08f);
            panelCol.center = new Vector3(0f, 1.1f, 0f);

            // 4. Tay nắm cửa (DoorHandle) gắn làm con của DoorPanel
            GameObject handleObj = null;
            if (handleFBX != null)
            {
                handleObj = (GameObject)PrefabUtility.InstantiatePrefab(handleFBX, panelObj.transform);
                handleObj.name = "DoorHandle";
                handleObj.transform.localPosition = Vector3.zero;
                handleObj.transform.localRotation = Quaternion.identity;

                if (metalMat != null)
                {
                    foreach (var rend in handleObj.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        rend.material = metalMat;
                    }
                }
            }

            // 5. Trigger Collider trên Root để Raycast / Trigger dễ dàng nhận diện từ cả 2 phía
            var rootCol = doorRoot.GetComponent<BoxCollider>();
            if (rootCol == null)
            {
                rootCol = doorRoot.AddComponent<BoxCollider>();
            }
            rootCol.isTrigger = true; // Dùng làm vùng trigger nhận diện tương tác
            rootCol.size = new Vector3(1.6f, 2.4f, 1.2f);
            rootCol.center = new Vector3(0f, 1.1f, 0f);

            // 6. Thêm NetworkObject và DoorInteractable cấu hình liên kết
            var netObj = doorRoot.AddComponent<NetworkObject>();
            var doorInteractable = doorRoot.AddComponent<DoorInteractable>();
            
            // Cấu hình qua SerializedObject để đảm bảo Unity Inspector lưu đúng tham chiếu
            SerializedObject so = new SerializedObject(doorInteractable);
            so.FindProperty("doorHinge").objectReferenceValue = hingeObj.transform;
            if (panelObj != null)
                so.FindProperty("doorPanel").objectReferenceValue = panelObj.transform;
            if (handleObj != null)
                so.FindProperty("doorHandle").objectReferenceValue = handleObj.transform;
            if (frameObj != null)
                so.FindProperty("doorFrame").objectReferenceValue = frameObj.transform;
            so.FindProperty("hingeSide").enumValueIndex = (int)HingeSide.Left;
            so.FindProperty("openSide").enumValueIndex = (int)DoorOpenSide.OpenLeft;
            so.FindProperty("autoAnchorToFrame").boolValue = true;
            so.FindProperty("openAngle").floatValue = 90f;
            so.FindProperty("smoothSpeed").floatValue = 8f;
            so.FindProperty("maxInteractionDistance").floatValue = 4.5f;
            so.ApplyModifiedProperties();

            Undo.RegisterCreatedObjectUndo(doorRoot, "Create Door");
            Selection.activeGameObject = doorRoot;

            Debug.Log($"[DoorSetupTool] Đã tạo Cửa tương tác hoàn chỉnh tại {position} (Bản lề: DoorHinge, Cánh: DoorPanel, Collider cứng: BoxCollider)!");
            return doorRoot;
        }
    }
}
