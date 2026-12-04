using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace OUTBREAK.EditorTools
{
    public static class SetupZombieCrawlAnimatorEditor
    {
        private const string ControllerPath = "Assets/Prefab/Character/Sur/Player V2/FPS_PlayerAnimator.controller";
        private const string CrawlClipPath = "Assets/Prefab/Character/Sur/Player V2/Amin/Zombie Crawl.anim";
        private const string ParamIsCrawling = "IsCrawling";
        private const string ParamCrawlSpeed = "CrawlSpeed";
        private const string StateZombieCrawl = "Zombie Crawl";
        private const string StateLocomotion = "Locomotion";

        [MenuItem("Tools/OUTBREAK/Setup Zombie Crawl Animator")]
        public static void SetupZombieCrawlAnimator()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                Debug.LogError($"[SetupZombieCrawlAnimator] AnimatorController not found at '{ControllerPath}'.");
                return;
            }

            var crawlClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(CrawlClipPath);
            if (crawlClip == null)
            {
                Debug.LogError($"[SetupZombieCrawlAnimator] AnimationClip not found at '{CrawlClipPath}'.");
                return;
            }

            EnsureParameter(controller, ParamIsCrawling, AnimatorControllerParameterType.Bool, defaultFloat: 0f);
            EnsureParameter(controller, ParamCrawlSpeed, AnimatorControllerParameterType.Float, defaultFloat: 1f);

            AnimatorStateMachine baseStateMachine = controller.layers[0].stateMachine;
            AnimatorState locomotionState = FindState(baseStateMachine, StateLocomotion);
            if (locomotionState == null)
            {
                Debug.LogError($"[SetupZombieCrawlAnimator] State '{StateLocomotion}' not found on Base Layer.");
                return;
            }

            AnimatorState crawlState = FindState(baseStateMachine, StateZombieCrawl);
            if (crawlState == null)
            {
                crawlState = baseStateMachine.AddState(StateZombieCrawl, new Vector3(360f, 180f, 0f));
            }

            crawlState.motion = crawlClip;
            crawlState.speed = 1f;
            crawlState.speedParameterActive = true;
            crawlState.speedParameter = ParamCrawlSpeed;

            // AnyState -> Zombie Crawl (IsCrawling == true)
            AnimatorStateTransition anyToCrawl = baseStateMachine.anyStateTransitions
                .FirstOrDefault(t => t.destinationState == crawlState);
            if (anyToCrawl == null)
            {
                anyToCrawl = baseStateMachine.AddAnyStateTransition(crawlState);
            }
            anyToCrawl.canTransitionToSelf = false;
            anyToCrawl.hasExitTime = false;
            anyToCrawl.duration = 0.15f;
            SetSingleCondition(anyToCrawl, AnimatorConditionMode.If, 0f, ParamIsCrawling);

            // Zombie Crawl -> Locomotion (IsCrawling == false)
            AnimatorStateTransition crawlToLocomotion = crawlState.transitions
                .FirstOrDefault(t => t.destinationState == locomotionState);
            if (crawlToLocomotion == null)
            {
                crawlToLocomotion = crawlState.AddTransition(locomotionState);
            }
            crawlToLocomotion.hasExitTime = false;
            crawlToLocomotion.duration = 0.15f;
            SetSingleCondition(crawlToLocomotion, AnimatorConditionMode.IfNot, 0f, ParamIsCrawling);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[SetupZombieCrawlAnimator] Configured '{StateZombieCrawl}' ({crawlClip.name}) with '{ParamIsCrawling}' & '{ParamCrawlSpeed}' on '{ControllerPath}'.");
        }

        private static void EnsureParameter(
            AnimatorController controller,
            string paramName,
            AnimatorControllerParameterType type,
            float defaultFloat)
        {
            AnimatorControllerParameter existing = controller.parameters.FirstOrDefault(p => p.name == paramName);
            if (existing != null)
            {
                if (existing.type == type) return;
                controller.RemoveParameter(existing);
            }

            controller.AddParameter(new AnimatorControllerParameter
            {
                name = paramName,
                type = type,
                defaultFloat = defaultFloat,
                defaultBool = false
            });
        }

        private static AnimatorState FindState(AnimatorStateMachine sm, string stateName)
        {
            foreach (ChildAnimatorState child in sm.states)
            {
                if (child.state != null && child.state.name == stateName)
                    return child.state;
            }
            return null;
        }

        private static void SetSingleCondition(
            AnimatorStateTransition transition,
            AnimatorConditionMode mode,
            float threshold,
            string parameter)
        {
            for (int i = transition.conditions.Length - 1; i >= 0; i--)
                transition.RemoveCondition(transition.conditions[i]);
            transition.AddCondition(mode, threshold, parameter);
        }
    }
}
