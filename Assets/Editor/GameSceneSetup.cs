using UnityEditor;
using UnityEngine;
using OUTBREAK.Core;

namespace OUTBREAK.Game.Editor
{
    public class GameSceneSetup : EditorWindow
    {
        [MenuItem("OUTBREAK/Setup Game Scene (Tạm)", false, 30)]
        public static void SetupGameScene()
        {
            // Create a parent object to hold everything
            GameObject environmentObj = new GameObject("Environment");

            // 1. Create a large main floor (Gray)
            GameObject mainFloor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            mainFloor.name = "MainFloor";
            mainFloor.transform.SetParent(environmentObj.transform);
            mainFloor.transform.position = Vector3.zero;
            mainFloor.transform.localScale = new Vector3(10, 1, 10); // 100x100 units
            
            Material grayMat = new Material(mainFloor.GetComponent<Renderer>().sharedMaterial);
            grayMat.color = Color.gray;
            mainFloor.GetComponent<Renderer>().material = grayMat;

            // 2. Create Spawn Area for DCA (Blue)
            CreateSpawnArea(environmentObj.transform, "SpawnArea_DCA", new Vector3(0, 0.01f, 40), Color.blue, PlayerRole.DCA);

            // 3. Create Spawn Area for Infected (Red)
            CreateSpawnArea(environmentObj.transform, "SpawnArea_Infected", new Vector3(-40, 0.01f, -40), Color.red, PlayerRole.Infected);

            // 4. Create Spawn Area for Survivor (Green)
            CreateSpawnArea(environmentObj.transform, "SpawnArea_Survivor", new Vector3(40, 0.01f, -40), Color.green, PlayerRole.Survivor);
            
            // 5. Setup a basic directional light if none exists
            if (Object.FindAnyObjectByType<Light>() == null)
            {
                GameObject lightObj = new GameObject("Directional Light");
                Light light = lightObj.AddComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(50, -30, 0);
            }

            Debug.Log("[OUTBREAK] Đã tạo xong môi trường tạm cho GameScene với các khu vực Spawn màu sắc!");
        }

        private static void CreateSpawnArea(Transform parent, string name, Vector3 position, Color color, PlayerRole role)
        {
            // Create colored floor pad
            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = name;
            pad.transform.SetParent(parent);
            pad.transform.position = position;
            pad.transform.localScale = new Vector3(10, 0.1f, 10); // 10x10 area

            Material mat = new Material(pad.GetComponent<Renderer>().sharedMaterial);
            mat.color = color;
            pad.GetComponent<Renderer>().material = mat;

            // Create a specific spawn point GameObject inside the pad
            GameObject spawnPoint = new GameObject($"SpawnPoint_{role}");
            spawnPoint.transform.SetParent(pad.transform);
            spawnPoint.transform.position = position + Vector3.up * 1f; // 1 unit above ground
            
            // Add a label using 3D Text (TextMeshPro)
            GameObject textObj = new GameObject("Label");
            textObj.transform.SetParent(parent); // Avoid inheriting the pad's skewed scale
            textObj.transform.position = position + Vector3.up * 0.2f;
            textObj.transform.rotation = Quaternion.Euler(90, 0, 0);
            
            TMPro.TextMeshPro textMesh = textObj.AddComponent<TMPro.TextMeshPro>();
            textMesh.text = $"{role} SPAWN";
            textMesh.fontSize = 12;
            textMesh.alignment = TMPro.TextAlignmentOptions.Center;
            textMesh.color = Color.white;
            textMesh.GetComponent<RectTransform>().sizeDelta = new Vector2(10, 5);
        }
    }
}
