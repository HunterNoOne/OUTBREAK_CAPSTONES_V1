using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor
{
    public static class SyncCharacterHoldPointTool
    {
        private const string TemplatePrefabPath = "Assets/Prefab/Character/Player_V2.prefab";
        private const string TargetPrefabPath = "Assets/Prefab/Character/Player_V2_2.prefab";

        [MenuItem("Outbreak/Tools/Sync Player_V2_2 ItemHoldPoint From Player_V2", false, 20)]
        public static void SyncItemHoldPoint()
        {
            GameObject templateRoot = PrefabUtility.LoadPrefabContents(TemplatePrefabPath);
            GameObject targetRoot = PrefabUtility.LoadPrefabContents(TargetPrefabPath);

            try
            {
                if (templateRoot == null || targetRoot == null)
                {
                    Debug.LogError("[SyncHoldPoint] Could not load Player_V2 or Player_V2_2 prefab.");
                    return;
                }

                Transform templateHold = FindHoldPoint(templateRoot.transform);
                Transform targetHold = FindHoldPoint(targetRoot.transform);

                if (templateHold == null || targetHold == null)
                {
                    Debug.LogError("[SyncHoldPoint] Missing ItemHoldPoint on Player_V2 or Player_V2_2.");
                    return;
                }

                Transform templateHand = templateHold.parent;
                Transform targetHand = targetHold.parent;

                if (templateHand == null || targetHand == null)
                {
                    Debug.LogError("[SyncHoldPoint] ItemHoldPoint must be parented under a hand bone.");
                    return;
                }

                // 1. Match exact world-space rotation of Player_V2's ItemHoldPoint
                targetHold.rotation = templateHold.rotation;

                // 2. Match exact world-space scale (1, 1, 1) compensating for targetHand.lossyScale
                Vector3 templateWorldScale = templateHold.lossyScale;
                Vector3 targetParentScale = targetHand.lossyScale;
                targetHold.localScale = new Vector3(
                    SafeDivide(templateWorldScale.x, targetParentScale.x),
                    SafeDivide(templateWorldScale.y, targetParentScale.y),
                    SafeDivide(templateWorldScale.z, targetParentScale.z));

                // 3. Match exact world-space offset from the RightHand bone
                Vector3 templateWorldOffsetFromHand = templateHold.position - templateHand.position;
                targetHold.position = targetHand.position + templateWorldOffsetFromHand;

                targetHold.name = "ItemHoldPoint";

                PrefabUtility.SaveAsPrefabAsset(targetRoot, TargetPrefabPath);
                Debug.Log($"[SyncHoldPoint] Synced Player_V2_2 ItemHoldPoint to match Player_V2! LocalPos={targetHold.localPosition}, LocalEuler={targetHold.localEulerAngles}, LocalScale={targetHold.localScale}");
            }
            finally
            {
                if (templateRoot != null) PrefabUtility.UnloadPrefabContents(templateRoot);
                if (targetRoot != null) PrefabUtility.UnloadPrefabContents(targetRoot);
            }
        }

        private static Transform FindHoldPoint(Transform root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Trim().Equals("ItemHoldPoint", System.StringComparison.OrdinalIgnoreCase))
                {
                    return t;
                }
            }
            return null;
        }

        private static float SafeDivide(float numerator, float denominator)
        {
            return Mathf.Abs(denominator) > 0.0001f ? numerator / denominator : 1f;
        }
    }
}
