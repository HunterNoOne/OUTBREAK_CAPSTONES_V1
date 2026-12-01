using System.Collections.Generic;
using Fusion;
using NUnit.Framework;
using Assert = NUnit.Framework.Assert;
using OUTBREAK.Core;
using OUTBREAK.Game;
using OUTBREAK.Lobby;

namespace OUTBREAK.Tests.Report5
{
    [TestFixture]
    public class TC06_RoleAssignmentTests
    {
        [SetUp]
        public void SetUp() => PlayerRoleRegistry.Clear();

        [TearDown]
        public void TearDown() => PlayerRoleRegistry.Clear();

        [Test]
        public void TC06_2_Registry_StoresAndReturnsAssignedRoles()
        {
            var p1 = PlayerRef.FromEncoded(1);
            var p2 = PlayerRef.FromEncoded(2);
            var p3 = PlayerRef.FromEncoded(3);

            PlayerRoleRegistry.SetRole(p1, PlayerRole.DCA);
            PlayerRoleRegistry.SetRole(p2, PlayerRole.Infected);
            PlayerRoleRegistry.SetRole(p3, PlayerRole.Survivor);

            Assert.AreEqual(PlayerRole.DCA, PlayerRoleRegistry.GetRole(p1));
            Assert.AreEqual(PlayerRole.Infected, PlayerRoleRegistry.GetRole(p2));
            Assert.AreEqual(PlayerRole.Survivor, PlayerRoleRegistry.GetRole(p3));
        }

        [Test]
        public void TC06_2_Registry_UnassignedPlayerDefaultsToSurvivor()
        {
            var unknown = PlayerRef.FromEncoded(99);
            Assert.AreEqual(PlayerRole.Survivor, PlayerRoleRegistry.GetRole(unknown));
        }

        [TestCase(4, 1, 1, 2)]
        [TestCase(6, 1, 1, 4)]
        public void TC06_2_DeterministicRoleComposition_MatchesSpec(
            int totalPlayers, int expectedDca, int expectedInfected, int expectedSurvivors)
        {
            var roles = new List<PlayerRole>(totalPlayers);
            for (int i = 0; i < totalPlayers; i++)
            {
                PlayerRole role = i == 0 ? PlayerRole.DCA : i == 1 ? PlayerRole.Infected : PlayerRole.Survivor;
                PlayerRoleRegistry.SetRole(PlayerRef.FromEncoded(i + 1), role);
                roles.Add(PlayerRoleRegistry.GetRole(PlayerRef.FromEncoded(i + 1)));
            }

            Assert.AreEqual(expectedDca, roles.FindAll(r => r == PlayerRole.DCA).Count);
            Assert.AreEqual(expectedInfected, roles.FindAll(r => r == PlayerRole.Infected).Count);
            Assert.AreEqual(expectedSurvivors, roles.FindAll(r => r == PlayerRole.Survivor).Count);
        }

        [Test]
        public void TC06_2_AutoAssignRoles_NullRunnerReturnsFalse()
        {
            Assert.IsFalse(RoleAssigner.AutoAssignRoles(null));
        }
    }
}
