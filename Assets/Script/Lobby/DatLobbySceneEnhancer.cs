using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Dark Stylized Sci-Fi Enhancer for Dat_UI and Dat_LobbyScene.
    /// Perfectly formats the 3D Stage, Podium Rune, Lighting, and FullHD 1920x1080 Canvas UI
    /// to match the dark stylized multiplayer lobby mockup 100%.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-50)]
    public partial class DatLobbySceneEnhancer : MonoBehaviour
    {
        private void OnEnable()
        {
            ApplyEnhancements();
        }

        private void Start()
        {
            ApplyEnhancements();
        }

        [ContextMenu("Refresh Dark Stylized UI")]
        public void ApplyEnhancements()
        {
            SetupCameraAndLights();
            Setup3DPodiumAndCharacter();
            SetupCanvasScaler();
            SetupTopHeaderBar();
            SetupLeftColumnUI();
            SetupRightPlayerListUI();
        }

        private void SetupCameraAndLights()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.04f, 0.06f, 0.10f, 1f);
                cam.transform.position = new Vector3(0f, 1.15f, -2.9f);
                cam.transform.rotation = Quaternion.Euler(5f, 0f, 0f);
                cam.fieldOfView = 48f;
            }

            GameObject cube = GameObject.Find("Cube");
            if (cube != null) cube.SetActive(false);

            GameObject lightObj = GameObject.Find("LobbyPodiumSpotlight");
            if (lightObj == null) lightObj = new GameObject("LobbyPodiumSpotlight");
            Light spot = lightObj.GetComponent<Light>();
            if (spot == null) spot = lightObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 8f;
            spot.spotAngle = 65f;
            spot.color = new Color(0.6f, 0.9f, 1f, 1f);
            spot.intensity = 2.5f;
            lightObj.transform.position = new Vector3(0f, 3.2f, 0f);
            lightObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private void Setup3DPodiumAndCharacter()
        {
            GameObject stage = GameObject.Find("LobbyPodiumStage");
            if (stage == null)
            {
                stage = new GameObject("LobbyPodiumStage");
                stage.transform.position = Vector3.zero;
            }

            // Base Cylinder
            Transform baseT = stage.transform.Find("BaseDisc");
            GameObject baseDisc = baseT != null ? baseT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseDisc.name = "BaseDisc";
            baseDisc.transform.SetParent(stage.transform, false);
            baseDisc.transform.localPosition = new Vector3(0f, -0.08f, 0f);
            baseDisc.transform.localScale = new Vector3(2.8f, 0.08f, 2.8f);
            var baseRenderer = baseDisc.GetComponent<MeshRenderer>();
            if (baseRenderer != null)
            {
                Material mat = new Material(Shader.Find("Standard"));
                mat.color = new Color(0.10f, 0.14f, 0.20f, 1f);
                mat.SetFloat("_Glossiness", 0.75f);
                baseRenderer.material = mat;
            }

            // Rune Decal Quad
            Sprite sprRune = Resources.Load<Sprite>("UI/spr_podium_rune");
            Transform runeT = stage.transform.Find("RuneFloorDecal");
            GameObject runeObj = runeT != null ? runeT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Quad);
            runeObj.name = "RuneFloorDecal";
            runeObj.transform.SetParent(stage.transform, false);
            runeObj.transform.localPosition = new Vector3(0f, 0.005f, 0f);
            runeObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            runeObj.transform.localScale = new Vector3(2.5f, 2.5f, 1f);
            var quadCollider = runeObj.GetComponent<Collider>();
            if (quadCollider != null) DestroyImmediate(quadCollider);
            var runeRenderer = runeObj.GetComponent<MeshRenderer>();
            if (runeRenderer != null)
            {
                Material runeMat = new Material(Shader.Find("Unlit/Transparent"));
                if (sprRune != null) runeMat.mainTexture = sprRune.texture;
                runeMat.color = new Color(0.1f, 0.9f, 1f, 0.95f);
                runeRenderer.material = runeMat;
            }

            // Backdrop Wall
            Transform backT = stage.transform.Find("BackdropWall");
            GameObject backdrop = backT != null ? backT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            backdrop.name = "BackdropWall";
            backdrop.transform.SetParent(stage.transform, false);
            backdrop.transform.localPosition = new Vector3(0f, 1.5f, 2.2f);
            backdrop.transform.localScale = new Vector3(10f, 5f, 0.2f);
            var backRenderer = backdrop.GetComponent<MeshRenderer>();
            if (backRenderer != null)
            {
                Material wallMat = new Material(Shader.Find("Standard"));
                wallMat.color = new Color(0.05f, 0.07f, 0.11f, 1f);
                backRenderer.material = wallMat;
            }

            // 3D Character Model
            GameObject charVisual = GameObject.Find("LobbyCharacterVisual");
            if (charVisual == null)
            {
                GameObject prefab = Resources.Load<GameObject>("Character/LobbyCharacter");
                if (prefab == null)
                {
                    #if UNITY_EDITOR
                    prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Character/Chubby_Male_Explorer_Character_(Animated__Idle).prefab");
                    #endif
                }
                if (prefab != null)
                {
                    charVisual = Instantiate(prefab, new Vector3(0f, 0.02f, 0f), Quaternion.Euler(0f, 180f, 0f));
                    charVisual.name = "LobbyCharacterVisual";
                    charVisual.transform.SetParent(stage.transform, true);
                }
            }
            if (charVisual != null)
            {
                Animator anim = charVisual.GetComponentInChildren<Animator>();
                if (anim != null) anim.enabled = true;
            }
        }

    }
}