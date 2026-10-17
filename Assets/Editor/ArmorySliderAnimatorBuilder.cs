using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Outbreak.Interaction;

namespace Outbreak.EditorTools
{
    public static class ArmorySliderAnimatorBuilder
    {
        public const string LockerFolder = "Assets/Prefabs/Weapon Locker";

        [MenuItem("OUTBREAK/Tủ Đồ/🎬 Tạo Animator Mở Từng Khay Riêng Biệt (Top & Bottom)", false, 20)]
        public static void BuildAnimatorForSelectionOrScene()
        {
            GameObject target = Selection.activeGameObject;
            if (target == null || (!target.name.ToLower().Contains("armory") && !target.name.ToLower().Contains("slider")))
            {
                target = GameObject.Find("armory_slider");
                if (target == null)
                {
                    var found = Object.FindObjectsByType<SingleDrawerInteractable>(FindObjectsSortMode.None);
                    if (found.Length > 0) target = found[0].transform.root.gameObject;
                }
            }

            BuildAnimator(target);
        }

        public static bool BuildAnimator(GameObject targetObj)
        {
            if (!Directory.Exists(LockerFolder))
            {
                Directory.CreateDirectory(LockerFolder);
            }

            string controllerPath = $"{LockerFolder}/armory_slider.controller";

            // Đường dẫn các file animation clip riêng cho từng khay
            string topIdlePath = $"{LockerFolder}/Top_Close_Idle.anim";
            string topOpenPath = $"{LockerFolder}/Top_Open.anim";
            string topClosePath = $"{LockerFolder}/Top_Close.anim";

            string btmIdlePath = $"{LockerFolder}/Bottom_Close_Idle.anim";
            string btmOpenPath = $"{LockerFolder}/Bottom_Open.anim";
            string btmClosePath = $"{LockerFolder}/Bottom_Close.anim";

            // 1. Xác định vị trí gốc của 2 khay
            string topDrawerPath = "Top-Drawer_3";
            string bottomDrawerPath = "Bottom-Drawer_0";
            Transform topTransform = null;
            Transform bottomTransform = null;

            Vector3 topInitialPos = Vector3.zero;
            Vector3 bottomInitialPos = Vector3.zero;

            if (targetObj != null)
            {
                topTransform = targetObj.transform.Find("Top-Drawer_3");
                bottomTransform = targetObj.transform.Find("Bottom-Drawer_0");

                if (topTransform == null || bottomTransform == null)
                {
                    foreach (Transform child in targetObj.transform)
                    {
                        string lower = child.name.ToLower();
                        if (lower.Contains("top") && lower.Contains("drawer"))
                        {
                            topTransform = child;
                            topDrawerPath = child.name;
                        }
                        else if (lower.Contains("bottom") && lower.Contains("drawer"))
                        {
                            bottomTransform = child;
                            bottomDrawerPath = child.name;
                        }
                    }
                }

                if (topTransform != null) topInitialPos = topTransform.localPosition;
                if (bottomTransform != null) bottomInitialPos = bottomTransform.localPosition;
            }

            float slideDistTop = 0.36f;
            float slideDistBottom = 0.36f;

            // 2. Tạo Clips cho Khay Trên (Top-Drawer)
            AnimationClip clipTopIdle = CreateOrLoadClip(topIdlePath);
            clipTopIdle.name = "Top_Close_Idle";
            clipTopIdle.frameRate = 60;
            clipTopIdle.ClearCurves();
            SetSingleDrawerCurves(clipTopIdle, topDrawerPath, topInitialPos, 0f, 0f, 1f);
            EditorUtility.SetDirty(clipTopIdle);

            AnimationClip clipTopOpen = CreateOrLoadClip(topOpenPath);
            clipTopOpen.name = "Top_Open";
            clipTopOpen.frameRate = 60;
            clipTopOpen.ClearCurves();
            SetSingleDrawerCurves(clipTopOpen, topDrawerPath, topInitialPos, 0f, slideDistTop, 0.55f);
            EditorUtility.SetDirty(clipTopOpen);

            AnimationClip clipTopClose = CreateOrLoadClip(topClosePath);
            clipTopClose.name = "Top_Close";
            clipTopClose.frameRate = 60;
            clipTopClose.ClearCurves();
            SetSingleDrawerCurves(clipTopClose, topDrawerPath, topInitialPos, slideDistTop, 0f, 0.45f);
            EditorUtility.SetDirty(clipTopClose);

            // 3. Tạo Clips cho Khay Dưới (Bottom-Drawer)
            AnimationClip clipBtmIdle = CreateOrLoadClip(btmIdlePath);
            clipBtmIdle.name = "Bottom_Close_Idle";
            clipBtmIdle.frameRate = 60;
            clipBtmIdle.ClearCurves();
            SetSingleDrawerCurves(clipBtmIdle, bottomDrawerPath, bottomInitialPos, 0f, 0f, 1f);
            EditorUtility.SetDirty(clipBtmIdle);

            AnimationClip clipBtmOpen = CreateOrLoadClip(btmOpenPath);
            clipBtmOpen.name = "Bottom_Open";
            clipBtmOpen.frameRate = 60;
            clipBtmOpen.ClearCurves();
            SetSingleDrawerCurves(clipBtmOpen, bottomDrawerPath, bottomInitialPos, 0f, slideDistBottom, 0.55f);
            EditorUtility.SetDirty(clipBtmOpen);

            AnimationClip clipBtmClose = CreateOrLoadClip(btmClosePath);
            clipBtmClose.name = "Bottom_Close";
            clipBtmClose.frameRate = 60;
            clipBtmClose.ClearCurves();
            SetSingleDrawerCurves(clipBtmClose, bottomDrawerPath, bottomInitialPos, slideDistBottom, 0f, 0.45f);
            EditorUtility.SetDirty(clipBtmClose);

            // 4. Tạo hoặc cấu hình AnimatorController 2-Layer độc lập
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            }

            // Đảm bảo có 2 tham số Bool: TopOpen và BottomOpen
            EnsureParameter(controller, "TopOpen", AnimatorControllerParameterType.Bool);
            EnsureParameter(controller, "BottomOpen", AnimatorControllerParameterType.Bool);

            // Xóa hết các Layer cũ để tạo mới 2 Layer chuẩn
            while (controller.layers.Length > 0)
            {
                controller.RemoveLayer(0);
            }

            // LAYER 0: Top Drawer Layer
            controller.AddLayer("Top Drawer Layer");
            var topLayer = controller.layers[0];
            topLayer.defaultWeight = 1.0f;
            var topSM = topLayer.stateMachine;

            var sTopIdle = topSM.AddState("Top_Close_Idle", new Vector3(250, 0, 0));
            sTopIdle.motion = clipTopIdle;
            var sTopOpen = topSM.AddState("Top_Open", new Vector3(520, -50, 0));
            sTopOpen.motion = clipTopOpen;
            var sTopClose = topSM.AddState("Top_Close", new Vector3(520, 70, 0));
            sTopClose.motion = clipTopClose;
            topSM.defaultState = sTopIdle;

            // Transitions cho Top Drawer
            var tTop1 = sTopIdle.AddTransition(sTopOpen);
            tTop1.AddCondition(AnimatorConditionMode.If, 0, "TopOpen");
            tTop1.hasExitTime = false;
            tTop1.duration = 0.08f;

            var tTop2 = sTopOpen.AddTransition(sTopClose);
            tTop2.AddCondition(AnimatorConditionMode.IfNot, 0, "TopOpen");
            tTop2.hasExitTime = false;
            tTop2.duration = 0.08f;

            var tTop3 = sTopClose.AddTransition(sTopOpen);
            tTop3.AddCondition(AnimatorConditionMode.If, 0, "TopOpen");
            tTop3.hasExitTime = false;
            tTop3.duration = 0.08f;

            var tTop4 = sTopClose.AddTransition(sTopIdle);
            tTop4.hasExitTime = true;
            tTop4.exitTime = 0.95f;
            tTop4.duration = 0.05f;

            // LAYER 1: Bottom Drawer Layer (Trọng số 1.0 để chạy song song)
            controller.AddLayer("Bottom Drawer Layer");
            var btmLayer = controller.layers[1];
            btmLayer.defaultWeight = 1.0f;
            var btmSM = btmLayer.stateMachine;

            var sBtmIdle = btmSM.AddState("Bottom_Close_Idle", new Vector3(250, 0, 0));
            sBtmIdle.motion = clipBtmIdle;
            var sBtmOpen = btmSM.AddState("Bottom_Open", new Vector3(520, -50, 0));
            sBtmOpen.motion = clipBtmOpen;
            var sBtmClose = btmSM.AddState("Bottom_Close", new Vector3(520, 70, 0));
            sBtmClose.motion = clipBtmClose;
            btmSM.defaultState = sBtmIdle;

            // Transitions cho Bottom Drawer
            var tBtm1 = sBtmIdle.AddTransition(sBtmOpen);
            tBtm1.AddCondition(AnimatorConditionMode.If, 0, "BottomOpen");
            tBtm1.hasExitTime = false;
            tBtm1.duration = 0.08f;

            var tBtm2 = sBtmOpen.AddTransition(sBtmClose);
            tBtm2.AddCondition(AnimatorConditionMode.IfNot, 0, "BottomOpen");
            tBtm2.hasExitTime = false;
            tBtm2.duration = 0.08f;

            var tBtm3 = sBtmClose.AddTransition(sBtmOpen);
            tBtm3.AddCondition(AnimatorConditionMode.If, 0, "BottomOpen");
            tBtm3.hasExitTime = false;
            tBtm3.duration = 0.08f;

            var tBtm4 = sBtmClose.AddTransition(sBtmIdle);
            tBtm4.hasExitTime = true;
            tBtm4.exitTime = 0.95f;
            tBtm4.duration = 0.05f;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 5. Gán Animator vào Target và thiết lập SingleDrawerInteractable trên từng khay
            if (targetObj != null)
            {
                Undo.RecordObject(targetObj, "Setup Individual Drawers");

                // Gán Animator trên Root
                Animator anim = targetObj.GetComponent<Animator>();
                if (anim == null) anim = targetObj.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;

                // Thiết lập Khay Trên
                if (topTransform != null)
                {
                    Undo.RecordObject(topTransform.gameObject, "Setup Top Drawer");
                    var topInteract = topTransform.GetComponent<SingleDrawerInteractable>();
                    if (topInteract == null) topInteract = topTransform.gameObject.AddComponent<SingleDrawerInteractable>();

                    SerializedObject soTop = new SerializedObject(topInteract);
                    soTop.FindProperty("drawerName").stringValue = "Ngăn Kéo Trên";
                    soTop.FindProperty("targetAnimator").objectReferenceValue = anim;
                    soTop.FindProperty("animatorBoolParam").stringValue = "TopOpen";
                    soTop.ApplyModifiedProperties();

                    topInteract.EnsureDrawerCollider();
                    EditorUtility.SetDirty(topTransform.gameObject);
                }

                // Thiết lập Khay Dưới
                if (bottomTransform != null)
                {
                    Undo.RecordObject(bottomTransform.gameObject, "Setup Bottom Drawer");
                    var btmInteract = bottomTransform.GetComponent<SingleDrawerInteractable>();
                    if (btmInteract == null) btmInteract = bottomTransform.gameObject.AddComponent<SingleDrawerInteractable>();

                    SerializedObject soBtm = new SerializedObject(btmInteract);
                    soBtm.FindProperty("drawerName").stringValue = "Ngăn Kéo Dưới";
                    soBtm.FindProperty("targetAnimator").objectReferenceValue = anim;
                    soBtm.FindProperty("animatorBoolParam").stringValue = "BottomOpen";
                    soBtm.ApplyModifiedProperties();

                    btmInteract.EnsureDrawerCollider();
                    EditorUtility.SetDirty(bottomTransform.gameObject);
                }

                EditorUtility.SetDirty(targetObj);

                Debug.Log($"<color=#00FFA3>[ArmorySlider] Đã cấu hình thành công MỞ TỪNG KHAY ĐỘC LẬP cho {targetObj.name}! Khay Trên: TopOpen, Khay Dưới: BottomOpen.</color>");
            }

            return true;
        }

        private static void EnsureParameter(AnimatorController controller, string paramName, AnimatorControllerParameterType type)
        {
            foreach (var p in controller.parameters)
            {
                if (p.name == paramName) return;
            }
            controller.AddParameter(paramName, type);
        }

        private static AnimationClip CreateOrLoadClip(string path)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            return clip;
        }

        private static void SetSingleDrawerCurves(AnimationClip clip, string drawerPath, Vector3 initialPos, float fromOffsetZ, float toOffsetZ, float duration)
        {
            AnimationCurve curveZ = AnimationCurve.EaseInOut(0f, initialPos.z + fromOffsetZ, duration, initialPos.z + toOffsetZ);
            clip.SetCurve(drawerPath, typeof(Transform), "m_LocalPosition.z", curveZ);

            AnimationCurve curveX = AnimationCurve.Constant(0f, duration, initialPos.x);
            clip.SetCurve(drawerPath, typeof(Transform), "m_LocalPosition.x", curveX);

            AnimationCurve curveY = AnimationCurve.Constant(0f, duration, initialPos.y);
            clip.SetCurve(drawerPath, typeof(Transform), "m_LocalPosition.y", curveY);
        }
    }
}
