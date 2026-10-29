using System;
using OUTBREAK.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace OUTBREAK.Editor
{
    /// <summary>Run from the menu or Unity -batchmode -executeMethod OUTBREAK.Editor.InfectedGameplayChecks.Run.</summary>
    public static class InfectedGameplayChecks
    {
        [MenuItem("Outbreak/QA & Debug/Infected Gameplay Regression Checks")]
        public static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(InfectedHudPrefabBuilder.PrefabPath) == null)
                InfectedHudPrefabBuilder.Build();
            CheckStamina();
            CheckMovementBuff();
            CheckMeleeGeometry();
            CheckSabotageCooldownConstants();
            Debug.Log("[Infected QA] PASS: stamina drain/recovery/exhaustion/snapshot, movement buffs, scaled melee reach/cone/wall occlusion, 60s sabotage cooldowns.");
        }

        private static void CheckStamina()
        {
            GameObject player = new GameObject("Stamina regression");
            try
            {
                PlayerStamina stamina = player.AddComponent<PlayerStamina>();
                stamina.ResetStamina();
                Require(!stamina.UpdateStamina(true, false, false, 1f), "Standing with Shift must not sprint.");
                Require(Mathf.Approximately(stamina.CurrentStamina, 100f), "Standing must not drain stamina.");
                Require(stamina.UpdateStamina(true, false, true, 1f), "Moving with Shift should sprint.");
                Require(Mathf.Approximately(stamina.CurrentStamina, 80f), "Sprint must drain 20 stamina per second.");
                stamina.UpdateStamina(true, false, true, 4f);
                Require(stamina.IsExhausted && !stamina.IsRunning && stamina.CurrentStamina == 0f, "Empty stamina must block sprint.");
                Require(!stamina.UpdateStamina(true, false, true, 1f), "Sprint must remain blocked below recovery threshold.");
                stamina.RestoreStamina(10f);
                Require(stamina.UpdateStamina(true, false, true, 0.1f), "Sufficient recovery must allow sprint again.");
                stamina.ApplySnapshot(42f, MovementState.Running, false);
                Require(stamina.CurrentStamina == 42f && stamina.IsRunning, "Client HUD must accept authoritative stamina and movement.");
            }
            finally { Object.DestroyImmediate(player); }
        }

        private static void CheckMovementBuff()
        {
            string[] paths = { "Assets/Prefab/Character/InfectedVersion2.prefab",
                "Assets/Prefab/Character/Chubby_Male_Explorer_Character_(Animated__Idle).prefab" };
            foreach (string path in paths)
            {
                GameObject player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                try
                {
                    PlayerStats stats = player.GetComponent<PlayerStats>();
                    Require(stats != null, "Both role paths require PlayerStats.");
                    Require(Mathf.Approximately(stats.GetInfectedMovementSpeed(true, false), 14f), "Both infected paths must sprint at 14.");
                    var ability = new SerializedObject(player.GetComponent<InfectedAbilityController>());
                    float bonus = ability.FindProperty("outbreakMoveBonus").floatValue;
                    stats.AddModifier(new StatModifier("test-outbreak", StatType.MoveSpeed, bonus));
                    Require(Mathf.Approximately(stats.GetInfectedMovementSpeed(true, false), 17.5f), "Outbreak must raise sprint to 17.5.");
                    stats.RemoveModifier("test-outbreak");
                    Require(Mathf.Approximately(stats.GetInfectedMovementSpeed(true, false), 14f), "Removing Outbreak must restore sprint.");
                }
                finally { Object.DestroyImmediate(player); }
            }
        }

        private static void CheckMeleeGeometry()
        {
            Scene scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            GameObject attacker = new GameObject("Scaled infected");
            GameObject target = new GameObject("Survivor collider");
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                SceneManager.MoveGameObjectToScene(attacker, scene);
                SceneManager.MoveGameObjectToScene(target, scene);
                SceneManager.MoveGameObjectToScene(wall, scene);
                attacker.transform.position = new Vector3(10000f, 0f, 0f);
                attacker.layer = target.layer = 3;
                CharacterController body = attacker.AddComponent<CharacterController>();
                body.radius = 0.47f;
                body.height = 1.1f;
                body.center = new Vector3(0f, 0.51f, 0f);
                attacker.transform.localScale = Vector3.one * 4f;
                CapsuleCollider survivor = target.AddComponent<CapsuleCollider>();
                survivor.radius = 0.896f;
                survivor.height = 2.632f;
                survivor.center = new Vector3(0f, 1.26f, 0f);
                target.transform.position = new Vector3(10000f, 0f, 3f);
                wall.transform.position = new Vector3(10000f, 1.5f, 30f);
                wall.transform.localScale = new Vector3(4f, 4f, 0.2f);
                Physics.SyncTransforms();
                PhysicsScene physics = scene.GetPhysicsScene();

                Vector3 origin = MeleeAttackQuery.GetOrigin(attacker.transform, Vector3.forward);
                Collider[] hits = new Collider[16];
                int count = physics.OverlapSphere(origin, 2f, hits, 1 << 3, QueryTriggerInteraction.Ignore);
                Require(Array.IndexOf(hits, survivor, 0, count) >= 0, "A survivor touching the scaled body must be within bite reach.");
                Require(MeleeAttackQuery.IsWithinCone(attacker.transform.position, Vector3.forward, target.transform.position, 90f), "Forward target must be accepted.");
                Require(!MeleeAttackQuery.IsWithinCone(attacker.transform.position, Vector3.forward, attacker.transform.position + Vector3.back * 3f, 90f), "Backward target must be rejected.");
                Vector3 center = attacker.transform.TransformPoint(body.center);
                Require(MeleeAttackQuery.HasLineOfSight(physics, center, survivor.bounds.center, 1 << 3), "Unobstructed target must be visible.");
                wall.transform.position = new Vector3(10000f, 1.5f, 2f);
                Physics.SyncTransforms();

                Require(!MeleeAttackQuery.HasLineOfSight(physics, center, survivor.bounds.center, 1 << 3), "Wall must block bite.");
                target.transform.position = new Vector3(10000f, 0f, 8f);
                Physics.SyncTransforms();

                count = physics.OverlapSphere(origin, 2f, hits, 1 << 3, QueryTriggerInteraction.Ignore);
                Require(Array.IndexOf(hits, survivor, 0, count) < 0, "Distant target must remain outside bite reach.");
            }
            finally
            {
                Object.DestroyImmediate(attacker);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(wall);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void CheckSabotageCooldownConstants()
        {
            Require(Mathf.Approximately(Outbreak.Interaction.FuelGeneratorInteractable.SabotageCooldownSeconds, 60f),
                "FuelGenerator sabotage cooldown must be exactly 60s.");
            Require(Mathf.Approximately(Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleInteractable.SabotageCooldownSeconds, 60f),
                "GeneratorPuzzle sabotage cooldown must be exactly 60s.");
            Require(Mathf.Approximately(Outbreak.CircuitMinigame.SecondaryRegulatorCircuitInteractable.SabotageCooldownSeconds, 60f),
                "SecondaryRegulator sabotage cooldown must be exactly 60s.");
            Require(Mathf.Approximately(Outbreak.Game.TaskManager.EBoxCutCooldown, 60f),
                "EBox cut cooldown must be exactly 60s.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("[Infected QA] " + message);
        }
    }
}
