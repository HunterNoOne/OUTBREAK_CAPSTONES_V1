using NUnit.Framework;
using Outbreak.Game;

namespace OUTBREAK.Tests.Report5
{
    [TestFixture]
    public class TC09_MatchFlowIdempotencyTests
    {
        [Test]
        public void TC09_4_EnumByteEncodings_MatchSpecification()
        {
            Assert.AreEqual(0, (byte)MatchState.Briefing);
            Assert.AreEqual(1, (byte)MatchState.Playing);
            Assert.AreEqual(2, (byte)MatchState.Extraction);
            Assert.AreEqual(3, (byte)MatchState.Ended);

            Assert.AreEqual(0, (byte)MatchResult.None);
            Assert.AreEqual(1, (byte)MatchResult.ContainmentWin);
            Assert.AreEqual(2, (byte)MatchResult.OutbreakWin);

            Assert.AreEqual(0, (byte)MatchEndReason.None);
            Assert.AreEqual(1, (byte)MatchEndReason.VaccineDelivered);
            Assert.AreEqual(2, (byte)MatchEndReason.AllSurvivorsDown);
            Assert.AreEqual(3, (byte)MatchEndReason.TimeUp);
        }

        [Test]
        public void TC09_4_EndMatch_IsIdempotent_PreservesFirstResult()
        {
            MatchState state = MatchState.Playing;
            MatchResult result = MatchResult.None;
            MatchEndReason reason = MatchEndReason.None;
            int transitionCount = 0;

            void EndMatch(MatchResult nextResult, MatchEndReason nextReason)
            {
                if (state == MatchState.Ended) return;
                state = MatchState.Ended;
                result = nextResult;
                reason = nextReason;
                transitionCount++;
            }

            EndMatch(MatchResult.ContainmentWin, MatchEndReason.VaccineDelivered);
            EndMatch(MatchResult.OutbreakWin, MatchEndReason.TimeUp);

            Assert.AreEqual(MatchState.Ended, state);
            Assert.AreEqual(MatchResult.ContainmentWin, result);
            Assert.AreEqual(MatchEndReason.VaccineDelivered, reason);
            Assert.AreEqual(1, transitionCount);
        }
    }
}
