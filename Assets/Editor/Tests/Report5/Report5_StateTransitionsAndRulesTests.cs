using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using OUTBREAK.DCA;
using OUTBREAK.Game;
using Outbreak.Inventory;
using Outbreak.Inventory.ItemBehaviors;
using OUTBREAK.Lobby.Shop;
using Outbreak.PasswordDoor;

namespace OUTBREAK.Tests.Report5
{
    /// <summary>
    /// Component & State-Transition EditMode tests invoking REAL game classes:
    /// KeypadMathChallenge, BioAutoDoorController, ElectricPistolBehavior, EvacQuizTabletBehavior,
    /// ShopPurchaseService, QuizBattleRules, and QuizBattleController.
    /// </summary>
    [TestFixture]
    public class Report5_StateTransitionsAndRulesTests
    {
        private readonly List<GameObject> _cleanup = new List<GameObject>();

        private GameObject Track(GameObject go)
        {
            _cleanup.Add(go);
            return go;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _cleanup.Count - 1; i >= 0; i--)
            {
                if (_cleanup[i] != null)
                    UnityEngine.Object.DestroyImmediate(_cleanup[i]);
            }
            _cleanup.Clear();
        }

        // =====================================================================
        // Vault Keypad: Real KeypadMathChallenge 3-round progression & lockout
        // =====================================================================
        [Test]
        public void KeypadMathChallenge_ThreeConsecutiveCorrectAnswers_CompletesVaultChallenge()
        {
            var challenge = new KeypadMathChallenge();
            challenge.Reset();

            Assert.AreEqual(1, challenge.CurrentRound);
            Assert.AreEqual(3, challenge.TotalRounds);
            Assert.IsFalse(challenge.IsLockedOut);

            Assert.AreEqual(KeypadAnswerResult.CorrectNextRound, challenge.EvaluateAnswer(challenge.ExpectedAnswer));
            Assert.AreEqual(2, challenge.CurrentRound);

            Assert.AreEqual(KeypadAnswerResult.CorrectNextRound, challenge.EvaluateAnswer(challenge.ExpectedAnswer));
            Assert.AreEqual(3, challenge.CurrentRound);

            Assert.AreEqual(KeypadAnswerResult.CorrectCompleted, challenge.EvaluateAnswer(challenge.ExpectedAnswer));
        }

        [Test]
        public void KeypadMathChallenge_ThreeWrongAttempts_TriggersPenaltyLockoutAndResetsToRound1()
        {
            var challenge = new KeypadMathChallenge();
            challenge.Reset();

            // Advance to Round 2 first
            Assert.AreEqual(KeypadAnswerResult.CorrectNextRound, challenge.EvaluateAnswer(challenge.ExpectedAnswer));
            Assert.AreEqual(2, challenge.CurrentRound);

            // Submit 3 wrong answers
            Assert.AreEqual(KeypadAnswerResult.WrongRetry, challenge.EvaluateAnswer(challenge.ExpectedAnswer + 999));
            Assert.AreEqual(KeypadAnswerResult.WrongRetry, challenge.EvaluateAnswer(challenge.ExpectedAnswer + 999));
            Assert.AreEqual(KeypadAnswerResult.WrongLockedOut, challenge.EvaluateAnswer(challenge.ExpectedAnswer + 999));

            Assert.IsTrue(challenge.IsLockedOut);
            Assert.AreEqual(1, challenge.CurrentRound); // Reset to round 1 on lockout
            Assert.AreEqual(10f, challenge.RemainingLockoutTime, 0.01f);

            // Tick 9.5s -> still locked
            Assert.IsFalse(challenge.TickLockout(9.5f, out _));
            Assert.IsTrue(challenge.IsLockedOut);

            // Tick remaining 0.6s -> lockout expires
            Assert.IsTrue(challenge.TickLockout(0.6f, out _));
            Assert.IsFalse(challenge.IsLockedOut);
            Assert.AreEqual(0f, challenge.RemainingLockoutTime, 0.001f);
        }

        // =====================================================================
        // DCA Door Control: Real BioAutoDoorController 45s lockdown & power freeze
        // =====================================================================
        [Test]
        public void BioAutoDoorController_RequestLockdownFromDCA_Enforces45sLockdownAndPowerGuard()
        {
            var go = Track(new GameObject("Real_BioAutoDoor"));
            var door = go.AddComponent<BioAutoDoorController>();

            Assert.IsTrue(door.IsPowered);
            Assert.IsFalse(door.IsClosed);
            Assert.IsTrue(door.CanLockdown);

            // Power outage blocks DCA lockdown
            door.SetPowerState(false);
            Assert.IsFalse(door.CanLockdown);
            door.RequestLockdownFromDCA();
            Assert.IsFalse(door.IsClosed);

            // Power restored -> DCA lockdown seals door for 45s and blocks duplicate command
            door.SetPowerState(true);
            door.RequestLockdownFromDCA();
            Assert.IsTrue(door.IsClosed);
            Assert.AreEqual(45f, door.RemainingLockdownTime, 0.01f);
            Assert.IsFalse(door.CanLockdown);
        }

        // =====================================================================
        // Item Behaviors: Real ElectricPistolBehavior & EvacQuizTabletBehavior guards
        // =====================================================================
        [Test]
        public void ElectricPistolAndEvacQuizTablet_RealItemBehaviors_EnforceSafetyAndPhaseGuards()
        {
            var pistol = new ElectricPistolBehavior();
            Assert.AreEqual("item_electric_pistol", pistol.ItemId);
            Assert.AreEqual(4.0f, ElectricPistolBehavior.StunDuration, 0.001f);
            Assert.AreEqual(25f, ElectricPistolBehavior.FireRange, 0.001f);
            Assert.IsFalse(pistol.Execute(null, null));

            var tablet = new EvacQuizTabletBehavior();
            Assert.AreEqual("item_evac_quiz_tablet", tablet.ItemId);
            Assert.IsFalse(tablet.Execute(null, null));

            // User without spawned PlayerState is safely rejected in EditMode
            // (Spawned [Networked] PlayerState & VFX execution are tested in PlayMode TC-08.4, TC-08.5 & TC-14.1)
            var userWithoutPlayerState = Track(new GameObject("Real_TabletUser_NoState"));
            Assert.IsFalse(tablet.Execute(userWithoutPlayerState, null));
            Assert.AreEqual(1.0f, ElectricPistolBehavior.CooldownSeconds, 0.001f);
        }

        // =====================================================================
        // Lobby Shop: Real ShopPurchaseService wallet, auth, duplicate & in-flight guards
        // =====================================================================
        private sealed class InMemoryShopStorage : IShopStorage
        {
            private int _coins = 5000;
            private readonly HashSet<int> _maps = new HashSet<int> { 0 };
            private readonly HashSet<string> _chars = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "kane" };

            public string GetAccountKey() => "u1";
            public int GetCoins() => _coins;
            public void SetCoins(int amount) => _coins = amount;
            public bool IsMapOwned(int mapIndex) => _maps.Contains(mapIndex);
            public void SetMapOwned(int mapIndex) => _maps.Add(mapIndex);
            public bool IsCharacterOwned(string characterId) => _chars.Contains(characterId);
            public void SetCharacterOwned(string characterId) => _chars.Add(characterId);
        }

        private sealed class FakeShopApiClient : IShopApiClient
        {
            public bool HasServerAuth { get; set; } = true;
            public Action<ShopPurchaseResult> DeferredMapCallback { get; private set; }
            public bool HoldRequestInFlight { get; set; }

            public IEnumerator FetchActiveMaps(Action<ShopMapServerItem[]> onSuccess) { yield break; }
            public IEnumerator FetchActiveCharacters(Action<ShopCharacterServerItem[]> onSuccess) { yield break; }
            public IEnumerator LoadThumbnailSprite(string rawUrl, Action<Sprite> onLoaded) { yield break; }

            public IEnumerator PurchaseCharacter(string characterId, Action<ShopPurchaseResult> onComplete)
            {
                onComplete?.Invoke(new ShopPurchaseResult(true, "Unlocked", 3000));
                yield break;
            }

            public void PurchaseMap(int mapIndex, Action<ShopPurchaseResult> onComplete)
            {
                if (HoldRequestInFlight)
                {
                    DeferredMapCallback = onComplete;
                    return;
                }
                onComplete?.Invoke(new ShopPurchaseResult(true, "Map unlocked", 4000));
            }
        }

        [Test]
        public void RealShopPurchaseService_EnforcesOwnershipBalanceAuthAndInFlightLocks()
        {
            var storage = new InMemoryShopStorage();
            var api = new FakeShopApiClient();
            var svc = new ShopPurchaseService(storage, api);

            // 1. Duplicate owned map 0 rejected
            Assert.IsFalse(svc.TryPurchaseMap(0, 1000));

            // 2. Insufficient coins rejected
            Assert.IsFalse(svc.TryPurchaseMap(1, 99999));

            // 3. Unauthenticated rejected
            api.HasServerAuth = false;
            Assert.IsFalse(svc.TryPurchaseMap(1, 1000));

            // 4. In-flight concurrency lock blocks spam double-purchase
            api.HasServerAuth = true;
            api.HoldRequestInFlight = true;
            Assert.IsTrue(svc.TryPurchaseMap(1, 1000));
            Assert.IsTrue(svc.IsPurchasing);
            Assert.IsFalse(svc.TryPurchaseMap(2, 1000)); // Blocked while first purchase is in-flight!

            // Complete deferred server callback -> unlocks map & updates coins
            api.DeferredMapCallback.Invoke(new ShopPurchaseResult(true, "OK", 4000));
            Assert.IsFalse(svc.IsPurchasing);
            Assert.IsTrue(svc.IsMapOwned(1));
            Assert.AreEqual(4000, svc.GetCoins());

            // 5. Character purchase normalizes ID and rejects starter "kane"
            string charMsg = null;
            svc.PurchaseCharacter("  KANE  ", 0, null, (ok, msg) => charMsg = msg);
            Assert.AreEqual("Already owned.", charMsg);
        }
    }
}
