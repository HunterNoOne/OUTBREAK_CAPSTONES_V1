using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class CameraSlimeAssetCheck
{
    [MenuItem("Outbreak/Infected/Validate Camera Slime Animation")]
    public static void Validate()
    {
        const string animationPath = "Assets/UI/Infected V2/Throw Object.fbx";
        const string controllerPath = "Assets/UI/Infected V2/InfectedV2.controller";
        AssetDatabase.ImportAsset(animationPath, ImportAssetOptions.ForceUpdate);

        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(animationPath)
            .OfType<AnimationClip>().FirstOrDefault(asset => asset.name == "ThrowSlime");
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        AnimatorControllerLayer layer = controller?.layers.FirstOrDefault(item => item.name == "Upper Body Attack");
        AnimatorState state = layer?.stateMachine.states.Select(child => child.state)
            .FirstOrDefault(child => child.name == "Throw Slime");
        bool valid = clip != null && state != null && state.motion == clip;
        Debug.Log($"[CameraSlimeAssetCheck] Clip: {(clip != null ? clip.name : "MISSING")}, "
            + $"length: {(clip != null ? clip.length : 0f):0.00}s, state: {(state != null ? state.name : "MISSING")}, valid: {valid}");
        if (!valid) throw new System.Exception("Camera slime animation import or controller reference is invalid.");
    }
}
