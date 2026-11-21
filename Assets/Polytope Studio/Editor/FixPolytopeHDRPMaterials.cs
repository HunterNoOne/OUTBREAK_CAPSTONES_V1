using UnityEngine;
using UnityEditor;
using System.IO;

namespace PolytopeStudio.EditorTools
{
    public static class FixPolytopeHDRPMaterials
    {
        [MenuItem("Tools/Polytope Studio/Setup HDRP Materials")]
        public static void SetupHDRPMaterials()
        {
            Shader litShader = Shader.Find("HDRP/Lit");
            Shader unlitShader = Shader.Find("HDRP/Unlit");

            if (litShader == null)
            {
                Debug.LogError("[Polytope Studio] Shader 'HDRP/Lit' not found! Make sure HDRP is properly installed and active.");
                return;
            }

            string materialsFolder = "Assets/Polytope Studio/Lowpoly_Environments/Sources/Materials";
            string texturesFolder = "Assets/Polytope Studio/Lowpoly_Environments/Sources/Textures";

            int fixedCount = 0;

            // Fix all materials in Materials folder
            string[] matFiles = Directory.GetFiles(materialsFolder, "*.mat", SearchOption.AllDirectories);
            foreach (string file in matFiles)
            {
                string assetPath = file.Replace('\\', '/');
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
                if (mat != null)
                {
                    ConfigureMaterialForHDRP(mat, litShader, unlitShader);
                    EditorUtility.SetDirty(mat);
                    fixedCount++;
                }
            }

            // Fix all materials in Textures folder
            string[] texMatFiles = Directory.GetFiles(texturesFolder, "*.mat", SearchOption.AllDirectories);
            foreach (string file in texMatFiles)
            {
                string assetPath = file.Replace('\\', '/');
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
                if (mat != null)
                {
                    ConfigureMaterialForHDRP(mat, litShader, unlitShader);
                    EditorUtility.SetDirty(mat);
                    fixedCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Polytope Studio] Successfully updated {fixedCount} materials for HDRP!");
            EditorUtility.DisplayDialog("Polytope Studio", $"Successfully configured {fixedCount} materials for HDRP!", "OK");
        }

        private static void ConfigureMaterialForHDRP(Material mat, Shader litShader, Shader unlitShader)
        {
            string name = mat.name.ToLower();

            if (name.Contains("skybox"))
            {
                if (unlitShader != null)
                {
                    mat.shader = unlitShader;
                }
                return;
            }

            mat.shader = litShader;

            bool isCutout = name.Contains("foliage") || name.Contains("leaves") || name.Contains("grass") || 
                           name.Contains("flower") || name.Contains("poppy") || name.Contains("pine");
            bool isWater = name.Contains("water");

            if (isWater)
            {
                mat.SetFloat("_SurfaceType", 1f); // Transparent
                mat.SetFloat("_BlendMode", 0f);
                mat.SetFloat("_SrcBlend", 1f);
                mat.SetFloat("_DstBlend", 10f);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_Smoothness", 0.85f);
                mat.SetFloat("_Metallic", 0.05f);
                mat.SetColor("_BaseColor", new Color(0.2f, 0.6f, 0.85f, 0.8f));
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.EnableKeyword("_ENABLE_FOG_ON_TRANSPARENT");
                mat.renderQueue = 3000;
            }
            else if (isCutout)
            {
                mat.SetFloat("_SurfaceType", 0f); // Opaque
                mat.SetFloat("_AlphaCutoffEnable", 1f);
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_AlphaCutoff", 0.5f);
                mat.SetFloat("_AlphaCutoffPostpass", 0.5f);
                mat.SetFloat("_AlphaCutoffPrepass", 0.5f);
                mat.SetFloat("_AlphaCutoffShadow", 0.5f);
                mat.SetFloat("_DoubleSidedEnable", 1f);
                mat.SetFloat("_DoubleSidedNormalMode", 1f);
                mat.SetFloat("_CullMode", 0f);
                mat.SetFloat("_CullModeForward", 0f);
                mat.SetFloat("_OpaqueCullMode", 0f);
                mat.SetFloat("_Smoothness", 0.15f);
                mat.SetFloat("_Metallic", 0f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_DOUBLESIDED_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = 2475;
            }
            else
            {
                mat.SetFloat("_SurfaceType", 0f);
                mat.SetFloat("_AlphaCutoffEnable", 0f);
                mat.SetFloat("_AlphaClip", 0f);
                mat.SetFloat("_DoubleSidedEnable", 0f);
                mat.SetFloat("_CullMode", 2f);
                mat.SetFloat("_CullModeForward", 2f);
                mat.SetFloat("_OpaqueCullMode", 2f);
                mat.SetFloat("_Smoothness", 0.15f);
                mat.SetFloat("_Metallic", 0f);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_DOUBLESIDED_ON");
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = -1;
            }

            mat.EnableKeyword("_DISABLE_SSR_TRANSPARENT");
            mat.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
        }
    }
}
