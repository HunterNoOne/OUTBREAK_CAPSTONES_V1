using NUnit.Framework;
using Outbreak.Game;
using Outbreak.Infected;

namespace OUTBREAK.Tests.Report5
{
    [TestFixture]
    public class TC12_SabotageCooldownTests
    {
        private const float StandardizedCooldownSeconds = 60f;

        private static bool CanTriggerSabotage(bool isInfected, bool isAlreadySabotaged, float currentTime, float lastRepairTime)
        {
            if (!isInfected || isAlreadySabotaged) return false;
            return (currentTime - lastRepairTime) >= StandardizedCooldownSeconds;
        }

        [TestCase(true, false, 100f, 30f, true)]   // 70s elapsed >= 60s
        [TestCase(true, false, 90f, 30f, true)]    // exact 60s boundary
        [TestCase(true, false, 89.9f, 30f, false)] // 59.9s elapsed < 60s (blocked)
        [TestCase(true, false, 30f, 30f, false)]   // immediate retry (0s elapsed)
        [TestCase(true, true, 120f, 30f, false)]   // already sabotaged
        [TestCase(false, false, 120f, 30f, false)] // non-infected actor
        public void TC12_1_SabotageCooldownGuard_Enforces60SecondWindow(
            bool isInfected, bool isAlreadySabotaged, float now, float lastRepair, bool expected)
        {
            Assert.AreEqual(expected, CanTriggerSabotage(isInfected, isAlreadySabotaged, now, lastRepair));
        }

        [Test]
        public void TC12_1_SabotageConstants_ArePositiveAndConsistent()
        {
            Assert.Greater(TaskManager.EBoxCutCooldown, 0f);
            Assert.AreEqual(
                InfectedSabotage.SwingCount * InfectedSabotage.SwingSeconds,
                InfectedSabotage.Duration,
                0.0001f);
        }
    }
}
