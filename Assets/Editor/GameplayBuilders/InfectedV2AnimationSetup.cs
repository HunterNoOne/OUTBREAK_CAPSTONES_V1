using System;
using System.Linq;
using Outbreak.Infected;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
public static class InfectedV2AnimationSetup
{
    static InfectedV2AnimationSetup()
    {
        EditorApplication.delayCall += EnsureSkillClips;
    }

    private static void EnsureSkillClips()
    {
        EnsurePowerUpClip();
        try
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (controller == null || model == null)
                return;

            AnimationClip paralysis = AssetDatabase.LoadAssetAtPath<AnimationClip>(RootFolder + "/InfectedV2_ParalysisScream.anim");
            if (paralysis != null && !HasState(controller, "Paralysis"))
                AddSkillState(controller, paralysis, "Paralysis", "Paralysis", new Vector3(520f, 80f));

            if (!HasState(controller, "Trail"))
            {
                const string headbuttPath = SourceFolder + "/Zombie Headbutt.fbx";
                const string trailPath = RootFolder + "/InfectedV2_Trail.anim";
                ConfigureAnimationImporter(headbuttPath, false);
                AnimationClip source = LoadMainClip(headbuttPath);
                AnimationClip trail = CreateCompatibleClip(model, source, trailPath, "InfectedV2_Trail");
                ValidateClipCompatibility(model, trail);
                AddSkillState(controller, trail, "Trail", "Trail", new Vector3(520f, 380f));
            }

            if (!HasStateWithClip(controller, ThrowSlimeStateName, CompatibleThrowSlimePath))
                SetupThrowSlime(controller, model);

            AssetDatabase.SaveAssets();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private static bool HasState(AnimatorController controller, string stateName)
    {
        return controller.layers.Any(layer =>
            layer.stateMachine != null
            && layer.stateMachine.states.Any(child =>
                child.state != null && child.state.name == stateName && child.state.motion != null));
    }

    private static void AddSkillState(
        AnimatorController controller,
        AnimationClip clip,
        string stateName,
        string triggerName,
        Vector3 position)
    {
        if (!controller.parameters.Any(parameter => parameter.name == triggerName))
            controller.AddParameter(triggerName, AnimatorControllerParameterType.Trigger);

        AnimatorControllerLayer attackLayer = controller.layers
            .FirstOrDefault(layer => layer.name == "Upper Body Attack");
        if (attackLayer == null)
            return;

        AnimatorStateMachine machine = attackLayer.stateMachine;
        AnimatorState state = machine.states
            .Select(child => child.state)
            .FirstOrDefault(child => child.name == stateName);
        if (state == null)
            state = machine.AddState(stateName, position);
        state.motion = clip;
        state.speed = 1f;

        if (!machine.anyStateTransitions.Any(transition => transition.destinationState == state))
            AddTriggeredTransition(machine, state, triggerName);
        if (machine.defaultState != null && !state.transitions.Any(transition => transition.destinationState == machine.defaultState))
            AddReturnTransition(state, machine.defaultState, 0.9f);

        EditorUtility.SetDirty(state);
        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(controller);
    }

    private static bool HasStateWithClip(AnimatorController controller, string stateName, string clipPath)
    {
        return controller.layers.Any(layer =>
            layer.stateMachine != null
            && layer.stateMachine.states.Any(child =>
                child.state != null && child.state.name == stateName && child.state.motion != null
                && AssetDatabase.GetAssetPath(child.state.motion) == clipPath));
    }

    // ── Chọi chất nhờn vào camera ────────────────────────────────────────

    private const string ThrowSlimeSourcePath = RootFolder + "/Throw Object.fbx";
    private const string CompatibleThrowSlimePath = RootFolder + "/InfectedV2_ThrowSlime.anim";
    private const string ThrowSlimeStateName = "Throw Slime";
    private const string ThrowSlimeTrigger = "ThrowSlime";
    // Khớp InfectedSabotage.AnimateCameraSlimeProjectile: cục nhờn rời tay sau 0.55s,
    // bay 0.25s, trúng đúng lúc Host bật trạng thái (CameraSlimeImpactSeconds = 0.8s).
    private const float ThrowSlimeReleaseSeconds = 0.55f;
    // Sau khi ném xong giữ tư thế thêm chút rồi trả tay về
    private const float ThrowSlimeFollowThroughSeconds = 0.45f;

    [MenuItem("Outbreak/Infected/Add Throw Slime Animation")]
    public static void BuildThrowSlimeOnly()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null || controller == null)
            throw new InvalidOperationException("Build Infected V2 Locomotion before adding Throw Slime.");
        SetupThrowSlime(controller, model);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    /// <summary>
    /// Clip Mixamo "Throw Object" có đường dẫn xương thiếu "Armature/" nên không điều khiển được rig Infected.
    /// Rebase giống các clip khác rồi gắn vào state Throw Slime trên layer Upper Body Attack.
    /// </summary>
    private static void SetupThrowSlime(AnimatorController controller, GameObject model)
    {
        ConfigureAnimationImporter(ThrowSlimeSourcePath, false);
        AnimationClip source = LoadMainClip(ThrowSlimeSourcePath);
        AnimationClip throwSlime = CreateCompatibleClip(model, source, CompatibleThrowSlimePath, "InfectedV2_ThrowSlime");
        ValidateClipCompatibility(model, throwSlime);

        float releaseTime = FindRightHandReleaseTime(model, throwSlime);
        // Tua nhanh để tay vung đúng mốc nhả cục nhờn; không chậm hơn clip gốc, không quá giật.
        float speed = Mathf.Clamp(releaseTime / ThrowSlimeReleaseSeconds, 1f, 3f);
        float exitTime = Mathf.Clamp(
            (releaseTime + ThrowSlimeFollowThroughSeconds * speed) / Mathf.Max(0.01f, throwSlime.length), 0.3f, 0.92f);

        AddSkillState(controller, throwSlime, ThrowSlimeStateName, ThrowSlimeTrigger, new Vector3(520f, 480f));
        AnimatorControllerLayer attackLayer = controller.layers.First(layer => layer.name == "Upper Body Attack");
        AnimatorState state = attackLayer.stateMachine.states
            .Select(child => child.state)
            .First(child => child.name == ThrowSlimeStateName);
        state.speed = speed;
        foreach (AnimatorStateTransition transition in state.transitions)
        {
            if (transition.conditions.Length > 0) continue; // Chỉ chỉnh transition tự trả về
            transition.hasExitTime = true;
            transition.exitTime = exitTime;
            transition.duration = 0.15f;
            EditorUtility.SetDirty(transition);
        }
        EditorUtility.SetDirty(state);
        EditorUtility.SetDirty(controller);

        Debug.Log(
            $"[Infected V2] Throw Slime = Throw Object (rebased). Clip {throwSlime.length:F2}s, " +
            $"tay vung mạnh nhất ở {releaseTime:F2}s → speed {speed:F2}, trả về ở {exitTime:P0}.");
    }

    /// <summary>Thời điểm bàn tay phải di chuyển nhanh nhất trong clip = lúc vung tay ném.</summary>
    private static float FindRightHandReleaseTime(GameObject model, AnimationClip clip)
    {
        GameObject instance = UnityEngine.Object.Instantiate(model);
        instance.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            Transform hand = instance.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(transform => transform.name.EndsWith(":RightHand", StringComparison.Ordinal));
            if (hand == null || clip.length <= 0f)
                return ThrowSlimeReleaseSeconds;

            const float step = 1f / 60f;
            float bestTime = ThrowSlimeReleaseSeconds;
            float bestSpeed = 0f;
            clip.SampleAnimation(instance, 0f);
            Vector3 previous = instance.transform.InverseTransformPoint(hand.position);
            for (float time = step; time <= clip.length; time += step)
            {
                clip.SampleAnimation(instance, time);
                Vector3 current = instance.transform.InverseTransformPoint(hand.position);
                float handSpeed = (current - previous).magnitude / step;
                if (handSpeed > bestSpeed)
                {
                    bestSpeed = handSpeed;
                    bestTime = time;
                }
                previous = current;
            }
            return bestTime;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(instance);
        }
    }

    private static void EnsurePowerUpClip()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            return;
        bool ready = controller.layers.Any(layer =>
            layer.stateMachine != null
            && layer.stateMachine.states.Any(child =>
                child.state != null && child.state.name == "Power Up" && child.state.motion != null));
        if (ready)
            return;
        try
        {
            BuildPowerUpOnly();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private const string RootFolder = "Assets/UI/Infected V2";
    private const string SourceFolder = RootFolder + "/source";
    private const string IdlePath = SourceFolder + "/Zombie Idle.fbx";
    private const string ModelPath = SourceFolder + "/Zombie_Rigged.fbx";
    private const string WalkPath = SourceFolder + "/Zombie Run.fbx";
    private const string RunPath = SourceFolder + "/Running Crawl.fbx";
    private const string JumpPath = SourceFolder + "/Mutant Jumping.fbx";
    private const string AttackPath = SourceFolder + "/Zombie Attack.fbx";
    private const string FeverCastPath = SourceFolder + "/Standing 1H Magic Attack 01.fbx";
    private const string PowerUpPath = SourceFolder + "/Sword And Shield Power Up.fbx";
    private const string CompatibleIdlePath = RootFolder + "/InfectedV2_Idle.anim";
    private const string CompatibleWalkPath = RootFolder + "/InfectedV2_Walk.anim";
    private const string CompatibleRunPath = RootFolder + "/InfectedV2_Run.anim";
    private const string CompatibleJumpPath = RootFolder + "/InfectedV2_Jump.anim";
    private const string CompatibleAttackPath = RootFolder + "/InfectedV2_Attack.anim";
    private const string CompatibleFeverCastPath = RootFolder + "/InfectedV2_FeverCast.anim";
    private const string CompatiblePowerUpPath = RootFolder + "/InfectedV2_PowerUp.anim";
    private const string AttackMaskPath = RootFolder + "/InfectedV2_UpperBody.mask";
    private const string ControllerPath = RootFolder + "/InfectedV2.controller";
    private const string MaterialPath = RootFolder + "/InfectedV2_HDRP.mat";
    private const string TestPrefabPath = RootFolder + "/InfectedV2_Animated.prefab";
    private const string NetworkPrefabPath = "Assets/Prefab/Character/InfectedVersion2.prefab";
    private const string PlayerPrefabPath = "Assets/Prefab/Character/Chubby_Male_Explorer_Character_(Animated__Idle).prefab";
    private const string PlayerV2PrefabPath = "Assets/Prefab/Character/Player_V2.prefab";
    private const string LobbyCharacterPath = "Assets/Resources/Character/LobbyCharacter.prefab";
    private const string VisualName = "InfectedV2Visual";
    private const float TargetHeight = 1.8f;

    [MenuItem("Outbreak/Infected/Build Infected Locomotion %#i")]
    public static void Build()
    {
        try
        {
            ConfigureTextureImporters();
            ConfigureModelRig();

            ConfigureAnimationImporter(IdlePath, true);
            ConfigureAnimationImporter(WalkPath, true);
            ConfigureAnimationImporter(RunPath, true);
            ConfigureAnimationImporter(JumpPath, false);
            ConfigureAnimationImporter(AttackPath, false);
            ConfigureAnimationImporter(FeverCastPath, false);
            ConfigureAnimationImporter(PowerUpPath, false);

            AnimationClip sourceIdle = LoadMainClip(IdlePath);
            AnimationClip sourceWalk = LoadMainClip(WalkPath);
            AnimationClip sourceRun = LoadMainClip(RunPath);
            AnimationClip sourceJump = LoadMainClip(JumpPath);
            AnimationClip sourceAttack = LoadMainClip(AttackPath);
            AnimationClip sourceFeverCast = LoadMainClip(FeverCastPath);
            AnimationClip sourcePowerUp = LoadMainClip(PowerUpPath);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
                throw new InvalidOperationException($"Cannot load model at {ModelPath}");

            AnimationClip idle = CreateCompatibleClip(model, sourceIdle, CompatibleIdlePath, "InfectedV2_Idle");
            AnimationClip walk = CreateCompatibleClip(model, sourceWalk, CompatibleWalkPath, "InfectedV2_Walk");
            AnimationClip run = CreateCompatibleClip(model, sourceRun, CompatibleRunPath, "InfectedV2_Run");
            AnimationClip jump = CreateCompatibleClip(model, sourceJump, CompatibleJumpPath, "InfectedV2_Jump");
            AnimationClip attack = CreateCompatibleClip(model, sourceAttack, CompatibleAttackPath, "InfectedV2_Attack");
            AnimationClip feverCast = CreateCompatibleClip(model, sourceFeverCast, CompatibleFeverCastPath, "InfectedV2_FeverCast");
            AnimationClip powerUp = CreateCompatibleClip(model, sourcePowerUp, CompatiblePowerUpPath, "InfectedV2_PowerUp");
            ValidateClipCompatibility(model, idle, walk, run, jump, attack, feverCast, powerUp);

            AnimatorController controller = CreateController(model, idle, walk, run, jump, attack);
            AddFeverCastState(controller, feverCast);
            AddPowerUpState(controller, powerUp);
            Material material = CreateOrUpdateMaterial();

            CreateTestPrefab(model, controller, material);
            float attackCameraDuration = Mathf.Clamp(attack.length / 2f * 0.72f, 0.75f, 1.05f);
            UpdateNetworkInfectedPrefab(model, controller, material, attackCameraDuration);
            UpdateRoleVisualReference(PlayerPrefabPath, controller, attackCameraDuration);
            UpdateRoleVisualReference(PlayerV2PrefabPath, controller, attackCameraDuration);
            UpdateRoleVisualReference(LobbyCharacterPath, controller, attackCameraDuration);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(TestPrefabPath);

            Debug.Log(
                "[Infected V2] Setup complete. Speed 0 = Zombie Idle, " +
                "Speed 0.5 = Zombie Run (Walk), Speed 1 = Running Crawl (Sprint), " +
                "Jump = Mutant Jumping, Attack = Zombie Attack. " +
                $"Test prefab: {TestPrefabPath}");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            throw;
        }
    }

    // Adds the skill animation without rebuilding the network prefab or other character prefabs.
    [MenuItem("Outbreak/Infected/Add Fever Cast Animation")]
    public static void BuildFeverCastOnly()
    {
        ConfigureAnimationImporter(FeverCastPath, false);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (model == null || controller == null)
            throw new InvalidOperationException("Build Infected V2 Locomotion before adding Fever Cast.");

        AnimationClip source = LoadMainClip(FeverCastPath);
        AnimationClip cast = CreateCompatibleClip(model, source, CompatibleFeverCastPath, "InfectedV2_FeverCast");
        ValidateClipCompatibility(model, cast);
        AddFeverCastState(controller, cast);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    [MenuItem("Outbreak/Infected/Add Power Up Animation")]
    public static void BuildPowerUpOnly()
    {
        ConfigureAnimationImporter(PowerUpPath, false);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (model == null || controller == null)
            throw new InvalidOperationException("Build Infected V2 Locomotion before adding Power Up.");

        AnimationClip source = LoadMainClip(PowerUpPath);
        AnimationClip powerUp = CreateCompatibleClip(model, source, CompatiblePowerUpPath, "InfectedV2_PowerUp");
        ValidateClipCompatibility(model, powerUp);
        AddPowerUpState(controller, powerUp);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Infected V2] Howl now plays Sword And Shield Power Up.");
    }

    private static void ConfigureModelRig()
    {
        ModelImporter importer = GetModelImporter(ModelPath);
        bool changed = importer.animationType != ModelImporterAnimationType.Generic
                       || importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel;

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        if (changed)
            importer.SaveAndReimport();

    }

    private static void ConfigureAnimationImporter(string assetPath, bool loop)
    {
        ModelImporter importer = GetModelImporter(assetPath);
        bool changed = importer.animationType != ModelImporterAnimationType.Generic
                       || importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.sourceAvatar = null;
        importer.importAnimation = true;
        importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;

        ModelImporterClipAnimation[] clips = importer.clipAnimations.Length > 0
            ? importer.clipAnimations
            : importer.defaultClipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            changed |= clips[i].loopTime != loop
                       || clips[i].loopPose != loop
                       || !clips[i].lockRootHeightY
                       || !clips[i].lockRootPositionXZ
                       || !clips[i].lockRootRotation;
            clips[i].loopTime = loop;
            clips[i].loopPose = loop;
            clips[i].lockRootHeightY = true;
            clips[i].lockRootPositionXZ = true;
            clips[i].lockRootRotation = true;
            clips[i].keepOriginalPositionY = false;
            clips[i].keepOriginalPositionXZ = false;
            clips[i].keepOriginalOrientation = false;
        }

        importer.clipAnimations = clips;
        if (changed)
            importer.SaveAndReimport();
    }

    private static ModelImporter GetModelImporter(string assetPath)
    {
        ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
        if (importer == null)
            throw new InvalidOperationException($"No ModelImporter found for {assetPath}");
        return importer;
    }

    private static AnimationClip LoadMainClip(string assetPath)
    {
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(candidate => !candidate.name.StartsWith("__preview__", StringComparison.Ordinal));

        if (clip == null)
            throw new InvalidOperationException($"No animation clip found in {assetPath}");
        return clip;
    }

    private static AnimationClip CreateCompatibleClip(
        GameObject model,
        AnimationClip source,
        string outputPath,
        string outputName)
    {
        var modelPaths = model.GetComponentsInChildren<Transform>(true)
            .Select(transform => AnimationUtility.CalculateTransformPath(transform, model.transform))
            .ToHashSet(StringComparer.Ordinal);
        string[] sourcePaths = AnimationUtility.GetCurveBindings(source)
            .Where(binding => binding.type == typeof(Transform) && !string.IsNullOrEmpty(binding.path))
            .Select(binding => binding.path)
            .Distinct()
            .ToArray();

        string prefix = FindBestPathPrefix(modelPaths, sourcePaths);
        int matchedPaths = sourcePaths.Count(path => modelPaths.Contains(prefix + path));
        if (sourcePaths.Length == 0 || matchedPaths == 0)
        {
            throw new InvalidOperationException(
                $"Cannot rebase animation '{source.name}' onto {ModelPath}.");
        }

        AnimationClip target = AssetDatabase.LoadAssetAtPath<AnimationClip>(outputPath);
        if (target == null)
        {
            target = new AnimationClip();
            AssetDatabase.CreateAsset(target, outputPath);
        }

        target.ClearCurves();
        target.name = outputName;
        target.frameRate = source.frameRate;
        target.wrapMode = source.wrapMode;
        target.legacy = source.legacy;

        foreach (EditorCurveBinding sourceBinding in AnimationUtility.GetCurveBindings(source))
        {
            EditorCurveBinding targetBinding = sourceBinding;
            if (!string.IsNullOrEmpty(targetBinding.path))
                targetBinding.path = prefix + targetBinding.path;
            AnimationUtility.SetEditorCurve(
                target,
                targetBinding,
                AnimationUtility.GetEditorCurve(source, sourceBinding));
        }

        foreach (EditorCurveBinding sourceBinding in AnimationUtility.GetObjectReferenceCurveBindings(source))
        {
            EditorCurveBinding targetBinding = sourceBinding;
            if (!string.IsNullOrEmpty(targetBinding.path))
                targetBinding.path = prefix + targetBinding.path;
            AnimationUtility.SetObjectReferenceCurve(
                target,
                targetBinding,
                AnimationUtility.GetObjectReferenceCurve(source, sourceBinding));
        }

        AnimationUtility.SetAnimationEvents(target, AnimationUtility.GetAnimationEvents(source));
        AnimationUtility.SetAnimationClipSettings(target, AnimationUtility.GetAnimationClipSettings(source));
        EditorUtility.SetDirty(target);

        Debug.Log(
            $"[Infected V2] Rebased {source.name} with prefix '{prefix}' " +
            $"({matchedPaths}/{sourcePaths.Length} transform paths matched).");
        return target;
    }

    private static string FindBestPathPrefix(System.Collections.Generic.HashSet<string> modelPaths, string[] sourcePaths)
    {
        if (sourcePaths.All(modelPaths.Contains))
            return string.Empty;

        string bestPrefix = string.Empty;
        int bestMatches = 0;
        foreach (string modelPath in modelPaths)
        {
            foreach (string sourcePath in sourcePaths)
            {
                if (!modelPath.EndsWith(sourcePath, StringComparison.Ordinal))
                    continue;

                string candidate = modelPath.Substring(0, modelPath.Length - sourcePath.Length);
                int matches = sourcePaths.Count(path => modelPaths.Contains(candidate + path));
                if (matches > bestMatches)
                {
                    bestMatches = matches;
                    bestPrefix = candidate;
                }
            }
        }

        return bestPrefix;
    }

    private static void ValidateClipCompatibility(GameObject model, params AnimationClip[] clips)
    {
        var transformPaths = model.GetComponentsInChildren<Transform>(true)
            .Select(transform => AnimationUtility.CalculateTransformPath(transform, model.transform))
            .ToHashSet(StringComparer.Ordinal);

        foreach (AnimationClip clip in clips)
        {
            EditorCurveBinding[] transformBindings = AnimationUtility.GetCurveBindings(clip)
                .Where(binding => binding.type == typeof(Transform))
                .ToArray();
            int matchedBindings = transformBindings.Count(binding => transformPaths.Contains(binding.path));

            if (transformBindings.Length == 0 || matchedBindings == 0)
            {
                string clipPathSample = string.Join(", ", transformBindings
                    .Select(binding => string.IsNullOrEmpty(binding.path) ? "<root>" : binding.path)
                    .Distinct()
                    .Take(8));
                string modelPathSample = string.Join(", ", transformPaths
                    .Where(path => !string.IsNullOrEmpty(path))
                    .Take(8));
                throw new InvalidOperationException(
                    $"Animation '{clip.name}' has no Transform curves matching the Zombie.fbx skeleton. " +
                    $"Clip paths: [{clipPathSample}]. Model paths: [{modelPathSample}].");
            }

            Debug.Log(
                $"[Infected V2] {clip.name}: {matchedBindings}/{transformBindings.Length} " +
                "Transform curves match Zombie.fbx.");
        }
    }

    private static AnimatorController CreateController(
        GameObject model,
        AnimationClip idle,
        AnimationClip walk,
        AnimationClip run,
        AnimationClip jump,
        AnimationClip attack)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        for (int layerIndex = controller.layers.Length - 1; layerIndex > 0; layerIndex--)
            controller.RemoveLayer(layerIndex);

        controller.parameters = new[]
        {
            NewParameter("Speed", AnimatorControllerParameterType.Float),
            NewParameter("Jump", AnimatorControllerParameterType.Trigger),
            NewParameter("Sniff", AnimatorControllerParameterType.Trigger),
            NewParameter("Attack", AnimatorControllerParameterType.Trigger),
            NewParameter("FeverCast", AnimatorControllerParameterType.Trigger),
            NewParameter("Howl", AnimatorControllerParameterType.Trigger),
            NewParameter("Fall", AnimatorControllerParameterType.Bool),
            NewParameter("Stun", AnimatorControllerParameterType.Bool),
        };

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        foreach (AnimatorStateTransition transition in stateMachine.anyStateTransitions.ToArray())
            stateMachine.RemoveAnyStateTransition(transition);
        foreach (ChildAnimatorState child in stateMachine.states.ToArray())
            stateMachine.RemoveState(child.state);

        BlendTree blendTree = AssetDatabase.LoadAllAssetsAtPath(ControllerPath)
            .OfType<BlendTree>()
            .FirstOrDefault();
        if (blendTree == null)
        {
            blendTree = new BlendTree
            {
                name = "Locomotion",
                hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(blendTree, controller);
        }

        blendTree.children = Array.Empty<ChildMotion>();
        blendTree.blendType = BlendTreeType.Simple1D;
        blendTree.blendParameter = "Speed";
        blendTree.useAutomaticThresholds = false;
        blendTree.minThreshold = 0f;
        blendTree.maxThreshold = 1f;
        blendTree.AddChild(idle, 0f);
        blendTree.AddChild(walk, 0.5f);
        blendTree.AddChild(run, 1f);

        AnimatorState locomotion = stateMachine.AddState("Locomotion", new Vector3(320f, 80f));
        locomotion.motion = blendTree;
        AnimatorState jumpState = stateMachine.AddState("Jump", new Vector3(560f, 10f));
        jumpState.motion = jump;
        jumpState.speed = 2f;
        stateMachine.defaultState = locomotion;

        AddTriggeredTransition(stateMachine, jumpState, "Jump");
        AddReturnTransition(jumpState, locomotion, 0.9f);

        AvatarMask upperBodyMask = CreateUpperBodyMask(model);
        controller.AddLayer("Upper Body Attack");
        AnimatorControllerLayer[] layers = controller.layers;
        AnimatorControllerLayer attackLayer = layers[layers.Length - 1];
        attackLayer.defaultWeight = 1f;
        attackLayer.blendingMode = AnimatorLayerBlendingMode.Override;
        attackLayer.avatarMask = upperBodyMask;
        layers[layers.Length - 1] = attackLayer;
        controller.layers = layers;

        AnimatorStateMachine attackMachine = attackLayer.stateMachine;
        AnimatorState empty = attackMachine.AddState("No Attack", new Vector3(260f, 80f));
        AnimatorState upperBodyAttack = attackMachine.AddState("Attack", new Vector3(520f, 80f));
        upperBodyAttack.motion = attack;
        upperBodyAttack.speed = 2f;
        attackMachine.defaultState = empty;
        AddTriggeredTransition(attackMachine, upperBodyAttack, "Attack");
        AddReturnTransition(upperBodyAttack, empty, 0.72f);

        EditorUtility.SetDirty(blendTree);
        EditorUtility.SetDirty(stateMachine);
        EditorUtility.SetDirty(attackMachine);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(
            ControllerPath,
            ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

        AnimatorController reloaded = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (reloaded == null)
            throw new InvalidOperationException($"Unity could not reload {ControllerPath} after creation.");
        return reloaded;
    }

    private static void AddFeverCastState(AnimatorController controller, AnimationClip cast)
    {
        if (!controller.parameters.Any(parameter => parameter.name == "FeverCast"))
            controller.AddParameter("FeverCast", AnimatorControllerParameterType.Trigger);

        AnimatorControllerLayer attackLayer = controller.layers
            .FirstOrDefault(layer => layer.name == "Upper Body Attack");
        if (attackLayer == null)
            throw new InvalidOperationException("Infected V2 controller is missing the Upper Body Attack layer.");

        AnimatorStateMachine machine = attackLayer.stateMachine;
        AnimatorState castState = machine.states
            .Select(child => child.state)
            .FirstOrDefault(state => state.name == "Fever Cast");
        if (castState == null)
            castState = machine.AddState("Fever Cast", new Vector3(520f, 180f));
        castState.motion = cast;
        castState.speed = 1.35f;

        if (!machine.anyStateTransitions.Any(transition => transition.destinationState == castState))
            AddTriggeredTransition(machine, castState, "FeverCast");
        if (!castState.transitions.Any(transition => transition.destinationState == machine.defaultState))
            AddReturnTransition(castState, machine.defaultState, 0.9f);

        EditorUtility.SetDirty(castState);
        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(controller);
    }

    private static void AddPowerUpState(AnimatorController controller, AnimationClip powerUp)
    {
        if (!controller.parameters.Any(parameter => parameter.name == "Howl"))
            controller.AddParameter("Howl", AnimatorControllerParameterType.Trigger);

        AnimatorControllerLayer attackLayer = controller.layers
            .FirstOrDefault(layer => layer.name == "Upper Body Attack");
        if (attackLayer == null)
            throw new InvalidOperationException("Infected V2 controller is missing the Upper Body Attack layer.");

        AnimatorStateMachine machine = attackLayer.stateMachine;
        AnimatorState powerState = machine.states
            .Select(child => child.state)
            .FirstOrDefault(state => state.name == "Power Up");
        if (powerState == null)
            powerState = machine.AddState("Power Up", new Vector3(520f, 280f));
        powerState.motion = powerUp;
        powerState.speed = 1f;

        if (!machine.anyStateTransitions.Any(transition => transition.destinationState == powerState))
            AddTriggeredTransition(machine, powerState, "Howl");
        if (!powerState.transitions.Any(transition => transition.destinationState == machine.defaultState))
            AddReturnTransition(powerState, machine.defaultState, 0.92f);

        EditorUtility.SetDirty(powerState);
        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(controller);
    }

    private static AvatarMask CreateUpperBodyMask(GameObject model)
    {
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(AttackMaskPath);
        if (mask == null)
        {
            mask = new AvatarMask { name = "InfectedV2_UpperBody" };
            AssetDatabase.CreateAsset(mask, AttackMaskPath);
        }

        Transform spine = model.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(transform => transform.name.EndsWith(":Spine", StringComparison.Ordinal));
        if (spine == null)
            throw new InvalidOperationException("Cannot locate Mixamo spine for Infected attack mask.");

        mask.transformCount = 0;
        mask.AddTransformPath(spine, true);
        for (int i = 0; i < mask.transformCount; i++)
            mask.SetTransformActive(i, true);
        EditorUtility.SetDirty(mask);
        return mask;
    }

    private static AnimatorControllerParameter NewParameter(
        string name,
        AnimatorControllerParameterType type)
    {
        return new AnimatorControllerParameter { name = name, type = type };
    }

    private static void AddTriggeredTransition(
        AnimatorStateMachine stateMachine,
        AnimatorState destination,
        string triggerName)
    {
        AnimatorStateTransition transition = stateMachine.AddAnyStateTransition(destination);
        transition.hasExitTime = false;
        transition.duration = 0.02f;
        transition.canTransitionToSelf = false;
        transition.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
    }

    private static void AddReturnTransition(
        AnimatorState source,
        AnimatorState locomotion,
        float exitTime)
    {
        AnimatorStateTransition transition = source.AddTransition(locomotion);
        transition.hasExitTime = true;
        transition.exitTime = exitTime;
        transition.duration = 0.12f;
    }

    private static void ConfigureTextureImporters()
    {
        ConfigureTexture(RootFolder + "/textures/BaseColor.png", TextureImporterType.Default, true);
        ConfigureTexture(RootFolder + "/textures/Normal.png", TextureImporterType.NormalMap, false);
        ConfigureTexture(RootFolder + "/textures/Roughness.png", TextureImporterType.Default, false);
    }

    private static void ConfigureTexture(string path, TextureImporterType type, bool sRgb)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return;

        if (importer.textureType == type && importer.sRGBTexture == sRgb)
            return;

        importer.textureType = type;
        importer.sRGBTexture = sRgb;
        importer.SaveAndReimport();
    }

    private static Material CreateOrUpdateMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        Shader shader = Shader.Find("HDRP/Lit");
        if (shader == null)
            throw new InvalidOperationException("HDRP/Lit shader was not found.");

        if (material == null)
        {
            material = new Material(shader) { name = "InfectedV2_HDRP" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        else
        {
            material.shader = shader;
        }

        Texture2D baseColor = AssetDatabase.LoadAssetAtPath<Texture2D>(RootFolder + "/textures/BaseColor.png");
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(RootFolder + "/textures/Normal.png");
        material.SetTexture("_BaseColorMap", baseColor);
        material.SetTexture("_NormalMap", normal);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_NormalScale", 1f);
        material.SetFloat("_Smoothness", 0.35f);
        material.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void CreateTestPrefab(GameObject model, RuntimeAnimatorController controller, Material material)
    {
        GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
        if (instance == null)
            throw new InvalidOperationException("Could not instantiate Zombie.fbx for the test prefab.");

        try
        {
            instance.name = "InfectedV2_Animated";
            SetupVisual(instance, controller, material, normalizeHeight: true);
            PrefabUtility.SaveAsPrefabAsset(instance, TestPrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(instance);
        }
    }

    private static void UpdateNetworkInfectedPrefab(
        GameObject model,
        RuntimeAnimatorController controller,
        Material material,
        float attackCameraDuration)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(NetworkPrefabPath);
        if (root == null)
            throw new InvalidOperationException($"Cannot open {NetworkPrefabPath}");

        try
        {
            Transform existingVisual = root.transform.Find(VisualName);
            if (existingVisual != null)
                UnityEngine.Object.DestroyImmediate(existingVisual.gameObject);

            GameObject visual = PrefabUtility.InstantiatePrefab(model, root.transform) as GameObject;
            if (visual == null)
                throw new InvalidOperationException("Could not add Zombie.fbx to the network Infected prefab.");

            visual.name = VisualName;
            visual.transform.SetAsLastSibling();
            SetLayerRecursively(visual, root.layer);
            Animator v2Animator = SetupVisual(visual, controller, material, normalizeHeight: true);

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.transform.IsChildOf(visual.transform))
                    renderer.enabled = false;
            }

            foreach (Animator animator in root.GetComponentsInChildren<Animator>(true))
            {
                if (animator != v2Animator)
                    animator.enabled = false;
            }

            InfectedAnimatorResolver resolver = root.GetComponent<InfectedAnimatorResolver>();
            if (resolver == null)
                resolver = root.AddComponent<InfectedAnimatorResolver>();
            resolver.Bind(v2Animator);
            EditorUtility.SetDirty(resolver);

            ConfigureAttackCamera(root, attackCameraDuration);

            PrefabUtility.SaveAsPrefabAsset(root, NetworkPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateRoleVisualReference(
        string prefabPath,
        RuntimeAnimatorController controller,
        float attackCameraDuration)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null)
            throw new InvalidOperationException($"Cannot open {prefabPath}");

        try
        {
            GameObject visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TestPrefabPath);
            MonoBehaviour roleVisualOwner = root.GetComponentsInChildren<MonoBehaviour>(true)
                .FirstOrDefault(component =>
                {
                    if (component == null)
                        return false;
                    SerializedObject serialized = new SerializedObject(component);
                    return serialized.FindProperty("infectedVisualPrefab") != null;
                });

            if (roleVisualOwner == null)
                return;

            SerializedObject owner = new SerializedObject(roleVisualOwner);
            owner.FindProperty("infectedVisualPrefab").objectReferenceValue = visualPrefab;
            owner.FindProperty("infectedAnimatorController").objectReferenceValue = controller;
            SerializedProperty scale = owner.FindProperty("infectedVisualWorldScale");
            if (scale != null)
                scale.floatValue = 1f;
            owner.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(roleVisualOwner);
            ConfigureAttackCamera(root, attackCameraDuration);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureAttackCamera(GameObject root, float duration)
    {
        PlayerCamera cameraController = root.GetComponentInChildren<PlayerCamera>(true);
        if (cameraController == null)
            return;

        SerializedObject camera = new SerializedObject(cameraController);
        camera.FindProperty("infectedCameraOffset").vector3Value = new Vector3(0f, -0.18f, 0.24f);
        camera.FindProperty("infectedAttackLocalOffset").vector3Value = new Vector3(0f, -0.22f, 0.18f);
        camera.FindProperty("infectedAttackEulerOffset").vector3Value = new Vector3(5f, 0f, 0f);
        camera.FindProperty("infectedAttackCameraDuration").floatValue = duration;
        camera.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(cameraController);
    }

    private static Animator SetupVisual(
        GameObject visual,
        RuntimeAnimatorController controller,
        Material material,
        bool normalizeHeight)
    {
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;

        Animator animator = visual.GetComponent<Animator>();
        if (animator == null)
            animator = visual.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.Normal;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            int materialCount = Math.Max(1, renderer.sharedMaterials.Length);
            renderer.sharedMaterials = Enumerable.Repeat(material, materialCount).ToArray();
            renderer.enabled = true;
        }

        if (normalizeHeight)
            NormalizeVisualHeight(visual);

        AddAnimatedCameraFollow(visual);

        return animator;
    }

    private static void AddAnimatedCameraFollow(GameObject visual)
    {
        Transform existing = visual.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(transform => transform.name.Equals("CameraFollow", StringComparison.OrdinalIgnoreCase));
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing.gameObject);

        Transform followBone = visual.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(transform => transform.name.EndsWith("Neck", StringComparison.OrdinalIgnoreCase))
            ?? visual.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(transform => transform.name.EndsWith("Spine2", StringComparison.OrdinalIgnoreCase))
            ?? visual.transform;

        GameObject marker = new GameObject("CameraFollow");
        marker.layer = visual.layer;
        marker.transform.SetParent(followBone, false);
        marker.transform.localPosition = Vector3.zero;
        marker.transform.localRotation = Quaternion.identity;
        marker.transform.localScale = Vector3.one;
    }

    private static void NormalizeVisualHeight(GameObject visual)
    {
        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        if (bounds.size.y <= 0.001f)
            return;

        float scale = TargetHeight / bounds.size.y;
        visual.transform.localScale *= scale;

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        float rootY = visual.transform.parent != null ? visual.transform.parent.position.y : 0f;
        Vector3 position = visual.transform.position;
        position.y += rootY - bounds.min.y;
        visual.transform.position = position;
    }

    private static void SetLayerRecursively(GameObject target, int layer)
    {
        target.layer = layer;
        foreach (Transform child in target.transform)
            SetLayerRecursively(child.gameObject, layer);
    }
}
