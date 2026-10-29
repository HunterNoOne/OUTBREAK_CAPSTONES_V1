using System.Collections;
using System.Reflection;
using Fusion;
using NUnit.Framework;
using OUTBREAK.Core;
using OUTBREAK.Game;
using Outbreak.Infected;
using Outbreak.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Assert = NUnit.Framework.Assert;

namespace OUTBREAK.Editor.Tests
{
    public class InfectedNetworkTests
    {
        [Test]
        public void StaminaMovementAndMeleeGeometry() => InfectedGameplayChecks.Run();

        [UnityTest]
        public IEnumerator AuthorityCombatAbilitiesAndRoleHud()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(200f, 1f, 200f);

            GameObject runnerObject = new GameObject("Infected regression runner");
            NetworkRunner runner = runnerObject.AddComponent<NetworkRunner>();
            runner.ProvideInput = true;
            InputCallbacks events = new InputCallbacks();
            events.Data = new NetworkInputData { SelectedToolbarSlot = -1 };

            runner.AddCallbacks(events);
            var start = runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Single,
                SceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>(),
                ObjectProvider = runnerObject.AddComponent<NetworkObjectProviderDefault>()
            });
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!start.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(start.IsCompleted && start.Result.Ok, "Offline Fusion runner must start.");
            PlayerRoleRegistry.SetRole(runner.LocalPlayer, PlayerRole.Infected);
            GameObject infectedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Character/InfectedVersion2.prefab");
            GameObject survivorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Character/Chubby_Male_Explorer_Character_(Animated__Idle).prefab");
            NetworkObject infected = runner.Spawn(infectedPrefab.GetComponent<NetworkObject>(), new Vector3(0f, 0.2f, 0f), Quaternion.identity, runner.LocalPlayer);
            NetworkObject survivor = runner.Spawn(survivorPrefab.GetComponent<NetworkObject>(), new Vector3(0f, 0.2f, 4f), Quaternion.identity);
            PlayerState target = survivor.GetComponent<PlayerState>();
            target.CurrentRole = PlayerRole.Survivor;
            InfectedAbilityController abilities = infected.GetComponent<InfectedAbilityController>();

            GameObject hudCanvas = new GameObject("HUD checks", typeof(Canvas));
            StaminaHUD staminaHud = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/Player/Prefabs/StaminaHUD.prefab"), hudCanvas.transform).GetComponent<StaminaHUD>();
            GameObject inventoryObject = new GameObject("Inventory checks", typeof(RectTransform));
            inventoryObject.transform.SetParent(hudCanvas.transform);
            InventoryUIManager inventory = inventoryObject.AddComponent<InventoryUIManager>();
            inventory.toolbarPanel = new GameObject("Toolbar", typeof(RectTransform));
            inventory.toolbarPanel.transform.SetParent(inventoryObject.transform);
            inventory.inventoryBagPanel = new GameObject("Bag", typeof(RectTransform));
            inventory.inventoryBagPanel.transform.SetParent(inventoryObject.transform);
            yield return WaitForTicks(runner, 0.6f);
            Assert.AreSame(infected.GetComponent<PlayerStamina>(), staminaHud.Source, "Infected stamina must bind without PlayerController.");
            Assert.IsTrue(staminaHud.UsesInfectedSkin, "Infected must use the jagged stamina skin.");
            Assert.IsFalse(inventory.toolbarPanel.activeSelf, "Infected must not see survivor inventory.");

            events.Data.Attack = true;
            yield return WaitForTicks(runner, 0.4f);
            events.Data.Attack = false;
                        if (target.DamagePercentage <= 0f)
            {
                Vector3 origin = MeleeAttackQuery.GetOrigin(infected.transform, Vector3.forward);
                CharacterController victimBody = survivor.GetComponent<CharacterController>();
                Debug.Log($"[Infected QA] Bite diagnostic: polls={events.Polls}, attackPolls={events.AttackPolls}, tick={runner.Tick}, attacker={infected.transform.position}, target={survivor.transform.position}, origin={origin}, targetCollider={victimBody.enabled}, targetBounds={victimBody.bounds}, sourceRole={infected.GetComponent<PlayerState>().CurrentRole}");
                Collider[] hits = Physics.OverlapSphere(origin, 2f, 1 << 3);
                foreach (Collider hit in hits) Debug.Log($"[Infected QA] Collider: {hit.name} {hit.bounds}");
                bool resolved = MeleeAttackQuery.Resolve(infected.GetComponent<PlayerState>(), infected.GetComponent<PlayerStats>(), infected.GetComponent<PlayerStats>().infectedProfile, origin, Vector3.forward, 2f, 1 << 3, abilities);
                Assert.Fail($"Queued bite missed. Direct authority query hit={resolved}, damage={target.DamagePercentage}");
            }

            target.DamagePercentage = 0f;
            target.CurrentDisease = DiseaseType.None;
            Teleport(infected, new Vector3(0f, 0.2f, 0f));
            Teleport(survivor, new Vector3(0f, 0.2f, 12f));
            events.Data.Ability1 = true;
            events.Data.Pitch = 6f;
            yield return WaitForTicks(runner, 0.1f);
            events.Data.Ability1 = false;
            events.Data.Attack = true;
            yield return WaitForTicks(runner, 0.1f);
            events.Data.Attack = false;
            Assert.AreEqual(0f, target.DamagePercentage, "Fever must not damage the target before reaching it.");
            yield return WaitForTicks(runner, 0.9f);
            Assert.GreaterOrEqual(target.DamagePercentage, 10f, "Fever projectile must damage on collision.");
            Assert.IsTrue(target.HasTemporaryStatus(TemporaryStatusEffect.Fever), "Fever must apply its temporary status.");

            events.Data.Sprint = true;
            events.Data.Move = Vector2.right;
            yield return WaitForTicks(runner, 0.5f);
            events.Data.Sprint = false;
            events.Data.Move = Vector2.zero;
            Assert.Less(staminaHud.Source.CurrentStamina, 99f, "The bound infected HUD must show actual sprint drain.");
            events.Data.Ability4 = true;
            yield return WaitForTicks(runner, 0.12f);
            events.Data.Ability4 = false;
            Assert.IsTrue(abilities.IsOutbreakWindingUp, "Key 4 must start the power-up windup.");
            yield return WaitForTicks(runner, 2.2f);
            Assert.IsTrue(abilities.IsOutbreakActive, "Key 4 must start Outbreak after the windup.");
            Assert.AreEqual(17.5f, infected.GetComponent<PlayerStats>().GetInfectedMovementSpeed(true, false), 0.01f);
            yield return WaitForTicks(runner, 8.1f);
            Assert.IsFalse(abilities.IsOutbreakActive, "Outbreak must end after its duration.");
            Assert.AreEqual(14f, infected.GetComponent<PlayerStats>().GetInfectedMovementSpeed(true, false), 0.01f);

            target.CureDisease(100f);
            target.ApplyTemporaryStatus(TemporaryStatusEffect.Fever, 0.2f);
            target.ApplyTemporaryStatus(TemporaryStatusEffect.Fever, 0.2f);
            Assert.AreEqual(2, target.GetTemporaryLevel(TemporaryStatusEffect.Fever));
            Assert.AreEqual(0, target.GetTemporaryLevel(TemporaryStatusEffect.Paralysis), "Fever must not build Paralysis.");
            yield return WaitForTicks(runner, 0.3f);
            Assert.IsFalse(target.HasTemporaryStatus(TemporaryStatusEffect.Fever));
            Assert.AreEqual(2, target.GetTemporaryLevel(TemporaryStatusEffect.Fever), "Exposure must persist across the gap before a skill is ready again.");
            target.ApplyTemporaryStatus(TemporaryStatusEffect.Fever, 1f);
            Assert.AreEqual(3, target.GetTemporaryLevel(TemporaryStatusEffect.Fever));
            for (int i = 0; i < 5; i++) target.ApplyTemporaryStatus(TemporaryStatusEffect.Fever, 1f);
            Assert.AreEqual(4, target.GetTemporaryLevel(TemporaryStatusEffect.Fever), "Exposure caps at IV.");
            target.ApplyTemporaryStatus(TemporaryStatusEffect.Paralysis, 30f);
            Assert.LessOrEqual(target.GetTemporaryStatusRemaining(TemporaryStatusEffect.Paralysis), 4.51f);
            yield return WaitForTicks(runner, 4.6f);
            target.ApplyTemporaryStatus(TemporaryStatusEffect.Paralysis, 3f);
            Assert.IsFalse(target.HasTemporaryStatus(TemporaryStatusEffect.Paralysis), "Recovery window must prevent permanent crowd control.");
            target.CureDisease(100f);
            Assert.IsFalse(target.HasAnyCondition, "Vaccine must clear residual exposure too.");
            target.ApplyDamageAndDisease(1f, DiseaseType.Weakness);
            target.ApplyDamageAndDisease(1f, DiseaseType.Weakness);
            Assert.AreEqual(6.8f, target.GetComponent<PlayerStats>().MoveSpeed, 0.01f);
            target.ApplyDamageAndDisease(1f, DiseaseType.Paralysis);
            target.ApplyDamageAndDisease(1f, DiseaseType.Paralysis);
            Assert.AreEqual(4.8f, target.GetComponent<PlayerStats>().MoveSpeed, 0.01f, "Changing disease at the same tier must replace modifiers.");
            target.CureDisease(100f);
            target.ApplyDamageAndDisease(1f, DiseaseType.Weakness);
            Assert.AreEqual(1, target.GetDiseaseLevel(DiseaseType.Weakness), "Cured diseases must restart at I.");
            Assert.AreEqual(7.2f, target.GetComponent<PlayerStats>().MoveSpeed, 0.01f);
            target.ApplyDamageAndDisease(1f, DiseaseType.Bleeding);
            target.HealWithMedkit();
            Assert.AreEqual(DiseaseType.None, target.CurrentDisease);
            Assert.AreEqual(0, target.GetDiseaseLevel(DiseaseType.Bleeding));
            runner.Despawn(infected);
            PlayerRoleRegistry.SetRole(runner.LocalPlayer, PlayerRole.Survivor);
            NetworkObject converted = runner.Spawn(survivorPrefab.GetComponent<NetworkObject>(), new Vector3(8f, 0.2f, 0f), Quaternion.identity, runner.LocalPlayer);
            yield return WaitForTicks(runner, 0.6f);
            Assert.IsTrue(inventory.toolbarPanel.activeSelf, "Survivor must regain inventory after respawn.");
            PlayerState convertedState = converted.GetComponent<PlayerState>();
            Assert.IsFalse(staminaHud.UsesInfectedSkin, "Survivor keeps the original HUD.");
            convertedState.ApplyDamageAndDisease(100f, DiseaseType.Weakness);
            yield return WaitForTicks(runner, 0.45f);
            PlayerConditionPresenter feedback = converted.GetComponentInChildren<PlayerConditionPresenter>(true);
            Assert.IsNotNull(feedback);
            Assert.Greater(feedback.DownedBlend, 0.9f, "Local downed state must activate camera feedback.");
            Assert.IsNull(survivor.GetComponentInChildren<PlayerConditionPresenter>(true), "Remote actors must not own local camera feedback.");
            convertedState.Revive(80f);
            yield return WaitForTicks(runner, 0.45f);
            Assert.Less(feedback.DownedBlend, 0.01f, "Revive must remove downed effects.");
            Assert.IsFalse(convertedState.HasAnyCondition);
            converted.GetComponent<PlayerStamina>().UpdateStamina(true, false, true, 2f);
            convertedState.IsIncapacitated = true;
            typeof(PlayerState).GetMethod("ConvertIntoInfected", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(convertedState, null);
            yield return WaitForTicks(runner, 0.2f);
            Assert.IsTrue(convertedState.IsInfected);
            Assert.IsTrue(staminaHud.UsesInfectedSkin);
            Assert.Less(staminaHud.Source.CurrentStamina, 70f, "Changing skin must not refill stamina.");
            Assert.IsFalse(inventory.toolbarPanel.activeSelf, "Conversion must hide inventory.");
            Assert.AreSame(converted.GetComponent<PlayerStamina>(), staminaHud.Source, "HUD must rebind after respawn/conversion.");
            Assert.AreEqual(14f, converted.GetComponent<PlayerStats>().GetInfectedMovementSpeed(true, false), 0.01f);

            var shutdown = runner.Shutdown();
            while (!shutdown.IsCompleted) yield return null;
            yield return new ExitPlayMode();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!Application.isPlaying) yield break;
            foreach (NetworkRunner runner in Object.FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None))
            {
                if (runner == null || !runner.IsRunning) continue;
                var shutdown = runner.Shutdown();
                while (!shutdown.IsCompleted) yield return null;
            }
            yield return new ExitPlayMode();
        }

        private sealed class InputCallbacks : INetworkRunnerCallbacks
        {
            public NetworkInputData Data;
            public int Polls;
            public int AttackPolls;
            public void OnInput(NetworkRunner runner, NetworkInput input) { Polls++; if (Data.Attack) AttackPolls++; input.Set(Data); }
            public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
            public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
            public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
            public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { }
            public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }
            public void OnShutdown(NetworkRunner runner, ShutdownReason reason) { }
            public void OnConnectedToServer(NetworkRunner runner) { }
            public void OnDisconnectedFromServer(NetworkRunner runner, Fusion.Sockets.NetDisconnectReason reason) { }
            public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
            public void OnConnectFailed(NetworkRunner runner, Fusion.Sockets.NetAddress address, Fusion.Sockets.NetConnectFailedReason reason) { }
            public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
            public void OnSessionListUpdated(NetworkRunner runner, System.Collections.Generic.List<SessionInfo> sessions) { }
            public void OnCustomAuthenticationResponse(NetworkRunner runner, System.Collections.Generic.Dictionary<string, object> data) { }
            public void OnHostMigration(NetworkRunner runner, HostMigrationToken token) { }
            public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, Fusion.Sockets.ReliableKey key, System.ArraySegment<byte> data) { }
            public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, Fusion.Sockets.ReliableKey key, float progress) { }
            public void OnSceneLoadStart(NetworkRunner runner) { }
            public void OnSceneLoadDone(NetworkRunner runner) { }
        }
        private static IEnumerator WaitForTicks(NetworkRunner runner, float seconds)
        {
            int until = runner.Tick.Raw + Mathf.CeilToInt(seconds / runner.DeltaTime);
            float timeout = Time.realtimeSinceStartup + Mathf.Max(20f, seconds * 4f);
            while (runner.Tick.Raw < until && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.GreaterOrEqual(runner.Tick.Raw, until, "Fusion simulation must advance to the requested tick.");
        }
        private static void Teleport(NetworkObject player, Vector3 position)
        {
            CharacterController body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = position;
            body.enabled = true;
        }
    }
}
