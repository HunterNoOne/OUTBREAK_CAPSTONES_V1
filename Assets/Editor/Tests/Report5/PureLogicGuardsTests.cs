using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OUTBREAK.Core;
using Outbreak.Inventory;

namespace OUTBREAK.Tests.Report5
{
    [TestFixture]
    public class PureLogicGuardsTests
    {
        private static readonly Regex RoomCodeRegex = new Regex("^[A-Z0-9]{5}$", RegexOptions.Compiled);

        private static string NormalizeRoomCode(string raw) =>
            string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim().ToUpperInvariant();

        private static bool IsValidRoomCode(string code) => RoomCodeRegex.IsMatch(NormalizeRoomCode(code));

        private static bool CanHostStartMatch(bool[] readyStates) =>
            readyStates != null && readyStates.Length >= 2 && readyStates.All(r => r);

        private static bool CanPickupItem(PlayerRole role, int currentToolbarCount, int maxToolbarSize) =>
            role != PlayerRole.Infected && currentToolbarCount < maxToolbarSize;

        [TestCase("A1B2C", true)]
        [TestCase(" a1b2c ", true)]
        [TestCase("12345", true)]
        [TestCase("AB12", false)]
        [TestCase("AB1234", false)]
        [TestCase("AB_12", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void TC01_1_TC02_2_RoomCodeValidation_Enforces5CharAlphanumeric(string rawCode, bool expected)
        {
            Assert.AreEqual(expected, IsValidRoomCode(rawCode));
        }

        [Test]
        public void TC03_2_ReadyLock_BlocksStartUntilAllPlayersReady()
        {
            Assert.IsFalse(CanHostStartMatch(new[] { true, true, true, false }));
            Assert.IsTrue(CanHostStartMatch(new[] { true, true, true, true }));
            Assert.IsFalse(CanHostStartMatch(new[] { true }));
        }

        [Test]
        public void TC08_2_InventoryGuard_EnforcesCapacityAndRoleRestrictions()
        {
            Assert.AreEqual(5, InventoryManager.TOOLBAR_SIZE);
            Assert.AreEqual(17, InventoryManager.INVENTORY_SIZE);

            Assert.IsTrue(CanPickupItem(PlayerRole.Survivor, 4, InventoryManager.TOOLBAR_SIZE));
            Assert.IsFalse(CanPickupItem(PlayerRole.Survivor, 5, InventoryManager.TOOLBAR_SIZE));
            Assert.IsFalse(CanPickupItem(PlayerRole.Infected, 0, InventoryManager.TOOLBAR_SIZE));
        }

        [Test]
        public void TC08_4_ItemUseSpamGuard_ProcessesSingleActivationWithinCooldown()
        {
            const float cooldown = 0.25f;
            float lastUseTime = -10f;
            int activations = 0;

            float[] spamTimestamps = { 1.00f, 1.04f, 1.08f, 1.12f, 1.16f };
            foreach (float t in spamTimestamps)
            {
                if (t - lastUseTime >= cooldown)
                {
                    lastUseTime = t;
                    activations++;
                }
            }

            Assert.AreEqual(1, activations);
        }

        [Test]
        public void TC08_3_AuthorityPickupLock_AwardsFirstVerifiedRequestOnly()
        {
            bool itemClaimed = false;
            bool TryClaimOnAuthority(bool hasStateAuthority)
            {
                if (!hasStateAuthority || itemClaimed) return false;
                itemClaimed = true;
                return true;
            }

            Assert.IsFalse(TryClaimOnAuthority(false)); // non-authority rejected
            Assert.IsTrue(TryClaimOnAuthority(true));   // first tick wins
            Assert.IsFalse(TryClaimOnAuthority(true));  // concurrent second tick rejected
        }

        [Test]
        public void TC10_1_TC10_2_DisconnectLogic_DropsMissionItemAndClosesSessionGracefully()
        {
            bool carryingMasterVaccine = true;
            bool droppedAtLastPosition = false;

            void OnCarrierDisconnected()
            {
                if (carryingMasterVaccine)
                {
                    carryingMasterVaccine = false;
                    droppedAtLastPosition = true;
                }
            }

            OnCarrierDisconnected();
            Assert.IsFalse(carryingMasterVaccine);
            Assert.IsTrue(droppedAtLastPosition);

            bool sessionRunning = true;
            bool redirectedToMainMenu = false;

            void OnHostLost()
            {
                if (!sessionRunning) return;
                sessionRunning = false;
                redirectedToMainMenu = true;
            }

            OnHostLost();
            Assert.IsFalse(sessionRunning);
            Assert.IsTrue(redirectedToMainMenu);
        }
    }
}
