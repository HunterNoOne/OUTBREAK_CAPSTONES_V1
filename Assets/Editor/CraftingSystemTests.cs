using System.Collections;
using Fusion;
using NUnit.Framework;
using Outbreak.Crafting;
using Outbreak.Interaction;
using Outbreak.Inventory;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Assert = NUnit.Framework.Assert;

namespace OUTBREAK.Editor.Tests
{
    public sealed class CraftingSystemTests
    {
        [Test]
        public void UnspawnedScenePickupPromptDoesNotReadNetworkState()
        {
            GameObject playerObject = new GameObject("Prompt test player");
            GameObject pickupObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefab/Crafting/Resources/BandageBundle.prefab"));
            try
            {
                PlayerController player = playerObject.AddComponent<PlayerController>();
                ItemPickupInteractable pickup = pickupObject.GetComponent<ItemPickupInteractable>();
                Assert.DoesNotThrow(() => pickup.GetInteractionPrompt(player));
                Assert.IsEmpty(pickup.GetInteractionPrompt(player));
            }
            finally
            {
                Object.DestroyImmediate(pickupObject);
                Object.DestroyImmediate(playerObject);
            }
        }

        [UnityTest]
        public IEnumerator SurvivorCraftingIsAtomicAndNetworkAuthoritative()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(100f, 1f, 100f);

            GameObject runnerObject = new GameObject("Crafting test runner");
            NetworkRunner runner = runnerObject.AddComponent<NetworkRunner>();
            runner.ProvideInput = true;
            TestCallbacks callbacks = new TestCallbacks();
            runner.AddCallbacks(callbacks);
            var start = runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Single,
                SceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>(),
                ObjectProvider = runnerObject.AddComponent<NetworkObjectProviderDefault>()
            });
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!start.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(start.IsCompleted && start.Result.Ok);

            PlayerRoleRegistry.SetRole(runner.LocalPlayer, PlayerRole.Survivor);
            NetworkObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefab/Character/Chubby_Male_Explorer_Character_(Animated__Idle).prefab")
                .GetComponent<NetworkObject>();
            NetworkObject playerObject = runner.Spawn(playerPrefab, new Vector3(0f, 0.2f, 0f),
                Quaternion.identity, runner.LocalPlayer);
            PlayerController player = playerObject.GetComponent<PlayerController>();
            InventoryManager inventory = player.Inventory;
            CraftingRecipe recipe = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(
                "Assets/Prefab/Crafting/Recipes/Recipe_Medkit.asset");
            Assert.IsNotNull(recipe);

            Clear(inventory);
            FillToolbar(inventory);
            Assert.IsTrue(inventory.AddItem("resource_bandage", 1));
            Assert.AreEqual("resource_bandage", inventory.Items[4].ItemId.ToString(),
                "Resources must enter the bag while the toolbar is full.");

            Clear(inventory);
            Assert.IsTrue(inventory.AddItem("resource_bandage", 12));
            Assert.AreEqual(5, inventory.Items[4].Amount);
            Assert.AreEqual(5, inventory.Items[5].Amount);
            Assert.AreEqual(2, inventory.Items[6].Amount);

            Clear(inventory);
            Set(inventory, 4, "resource_bandage", 1);
            Set(inventory, 9, "resource_bandage", 1);
            Set(inventory, 10, "resource_antiseptic", 1);
            Set(inventory, 15, "resource_medical_case", 1);
            Assert.IsTrue(inventory.TryCraftTransaction(recipe));
            Assert.AreEqual(0, inventory.CountItem("resource_bandage"));
            Assert.AreEqual(1, inventory.CountItem("item_medkit"));

            Clear(inventory);
            for (int i = 0; i < InventoryManager.INVENTORY_SIZE; i++) Set(inventory, i, "item_energy", 1);
            Set(inventory, 4, "resource_bandage", 3);
            Set(inventory, 5, "resource_antiseptic", 2);
            Set(inventory, 6, "resource_medical_case", 2);
            Assert.IsFalse(inventory.TryCraftTransaction(recipe));
            Assert.AreEqual(3, inventory.CountItem("resource_bandage"));
            Assert.AreEqual(2, inventory.CountItem("resource_antiseptic"));
            Assert.AreEqual(2, inventory.CountItem("resource_medical_case"));
            Assert.AreEqual(0, inventory.CountItem("item_medkit"));

            GameObject stationPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefab/Crafting/MedicalCraftingStation.prefab");
            Assert.IsNotNull(stationPrefab);
            NetworkObject stationObject = runner.Spawn(stationPrefab.GetComponent<NetworkObject>(),
                new Vector3(0f, 0f, 2.2f), Quaternion.identity);
            CraftingStationInteractable station = stationObject.GetComponent<CraftingStationInteractable>();
            Assert.IsTrue(station.CanInteract(player));
            playerObject.GetComponent<PlayerState>().CurrentRole = PlayerRole.DCA;
            Assert.IsFalse(station.CanInteract(player), "Crafting is Survivor-only.");
            playerObject.GetComponent<PlayerState>().CurrentRole = PlayerRole.Infected;
            Assert.IsFalse(station.CanInteract(player), "Infected cannot use Survivor crafting.");
            playerObject.GetComponent<PlayerState>().CurrentRole = PlayerRole.Survivor;

            var vaccine = station.RecipeDatabase.GetById("recipe_vaccine");
            Assert.IsNotNull(vaccine);
            Assert.IsFalse(player.HasRecipe(vaccine));
            station.RequestUnlock(player, vaccine.recipeId);
            yield return WaitForTicks(runner, 0.2f);
            Assert.IsFalse(player.HasRecipe(vaccine), "Zero SP cannot unlock.");
            player.RPC_AddSkillPoint(2);
            yield return WaitForTicks(runner, 0.2f);
            station.RequestUnlock(player, vaccine.recipeId);
            yield return WaitForTicks(runner, 0.2f);
            Assert.AreEqual(2, player.SkillPoints, "Missing loot points must not consume SP.");
            for (int i = 0; i < 3; i++)
            {
                var point = new GameObject("Loot " + i, typeof(CraftingLootSpawnPoint));
                point.transform.position = new Vector3(10 + i * 3, 0, 10);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(point, station.gameObject.scene);
            }
            station.RequestCraft(player, vaccine.recipeId);
            yield return WaitForTicks(runner, 0.2f);
            Assert.IsFalse(station.IsCrafting, "Locked recipe rejected by authority.");
            station.RequestUnlock(player, vaccine.recipeId);
            yield return WaitForTicks(runner, 0.2f);
            Assert.IsTrue(player.HasRecipe(vaccine));
            Assert.AreEqual(1, player.SkillPoints);
            int lootCount = Object.FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None).Length;
            Assert.AreEqual(3, lootCount);
            station.RequestUnlock(player, vaccine.recipeId);
            yield return WaitForTicks(runner, 0.2f);
            Assert.AreEqual(1, player.SkillPoints, "Duplicate unlock must not charge again.");
            Assert.AreEqual(lootCount, Object.FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None).Length);
            var other = runner.Spawn(playerPrefab, new Vector3(20, 0.2f, 0), Quaternion.identity);
            var otherPlayer = other.GetComponent<PlayerController>();
            other.GetComponent<PlayerState>().CurrentRole = PlayerRole.Survivor;
            Assert.IsFalse(otherPlayer.HasRecipe(vaccine), "Unlock must stay personal.");
            runner.Despawn(other);

            Clear(inventory);
            inventory.AddItem("resource_bandage", 2);
            inventory.AddItem("resource_antiseptic", 1);
            inventory.AddItem("resource_medical_case", 1);
            station.RequestCraft(player, recipe.recipeId);
            station.RequestCraft(player, recipe.recipeId); // Duplicate request must not duplicate output.
            yield return WaitForTicks(runner, recipe.craftDuration + 0.3f);
            Assert.AreEqual(1, inventory.CountItem("item_medkit"));
            Assert.AreEqual(0, inventory.CountItem("resource_bandage"));
            Assert.IsFalse(station.IsCrafting);

            Clear(inventory);
            inventory.AddItem("resource_bandage", 2);
            inventory.AddItem("resource_antiseptic", 1);
            inventory.AddItem("resource_medical_case", 1);
            station.RequestCraft(player, recipe.recipeId);
            yield return WaitForTicks(runner, 0.2f);
            playerObject.GetComponent<PlayerState>().CurrentRole = PlayerRole.Infected;
            yield return WaitForTicks(runner, 0.2f);
            Assert.IsFalse(station.IsCrafting);
            Assert.AreEqual(2, inventory.CountItem("resource_bandage"),
                "Role change cancels without consuming materials.");
            Assert.AreEqual(0, inventory.CountItem("item_medkit"));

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
                if (!runner.IsRunning) continue;
                var shutdown = runner.Shutdown();
                while (!shutdown.IsCompleted) yield return null;
            }
            yield return new ExitPlayMode();
        }

        private static void Clear(InventoryManager inventory)
        {
            for (int i = 0; i < InventoryManager.INVENTORY_SIZE; i++)
                inventory.Items.Set(i, default);
        }

        private static void FillToolbar(InventoryManager inventory)
        {
            for (int i = 0; i < InventoryManager.TOOLBAR_SIZE; i++) Set(inventory, i, "Key", 1);
        }

        private static void Set(InventoryManager inventory, int index, string itemId, int amount)
            => inventory.Items.Set(index, new InventoryItem { ItemId = itemId, Amount = amount });

        private static IEnumerator WaitForTicks(NetworkRunner runner, float seconds)
        {
            int target = runner.Tick.Raw + Mathf.CeilToInt(seconds / runner.DeltaTime);
            float timeout = Time.realtimeSinceStartup + Mathf.Max(20f, seconds * 4f);
            while (runner.Tick.Raw < target && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.GreaterOrEqual(runner.Tick.Raw, target);
        }

        private sealed class TestCallbacks : INetworkRunnerCallbacks
        {
            public void OnInput(NetworkRunner runner, NetworkInput input)
                => input.Set(new NetworkInputData { SelectedToolbarSlot = -1 });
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
    }
}
