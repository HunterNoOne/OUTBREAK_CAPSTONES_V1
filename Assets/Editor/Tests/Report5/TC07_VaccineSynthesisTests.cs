using System;
using System.Collections.Generic;
using NUnit.Framework;
using Outbreak.Game;
using UnityEngine;

namespace OUTBREAK.Tests.Report5
{
    [TestFixture]
    public class TC07_VaccineSynthesisTests
    {
        private const string MasterVaccineId = "item_vaccine_ultra";

        [Test]
        public void TC07_3_Pour_ConservesTotalLiquidVolume()
        {
            int a = 8, b = 0, c = 0;
            int transferred = VaccineSynthesisPuzzle.Pour(8, 5, 3, ref a, ref b, ref c, 0, 1);

            Assert.AreEqual(5, transferred);
            Assert.AreEqual(3, a);
            Assert.AreEqual(5, b);
            Assert.AreEqual(0, c);
            Assert.AreEqual(8, a + b + c);
        }

        [Test]
        public void TC07_3_Pour_InvalidOrSelfTransfer_ReturnsZeroAndPreservesVolume()
        {
            int a = 8, b = 0, c = 0;
            Assert.AreEqual(0, VaccineSynthesisPuzzle.Pour(8, 5, 3, ref a, ref b, ref c, 0, 0));
            Assert.AreEqual(0, VaccineSynthesisPuzzle.Pour(8, 5, 3, ref a, ref b, ref c, -1, 1));
            Assert.AreEqual(0, VaccineSynthesisPuzzle.Pour(8, 5, 3, ref a, ref b, ref c, 1, 2)); // empty source
            Assert.AreEqual(8, a + b + c);
        }

        [Test]
        public void TC07_4_SolveVial_BFS_FindsOptimalPathToTarget()
        {
            bool solved = VaccineSynthesisPuzzle.SolveVial(8, 5, 3, 8, 0, 0, 2, out List<VaccineSynthesisPuzzle.VialStep> path);

            Assert.IsTrue(solved);
            Assert.IsNotNull(path);
            Assert.Greater(path.Count, 0);
            Assert.AreEqual(2, path[path.Count - 1].AfterC);

            foreach (var step in path)
            {
                Assert.AreEqual(8, step.AfterA + step.AfterB + step.AfterC);
                Assert.That(step.AfterA, Is.InRange(0, 8));
                Assert.That(step.AfterB, Is.InRange(0, 5));
                Assert.That(step.AfterC, Is.InRange(0, 3));
            }
        }

        [Test]
        public void TC07_4_SolveVial_AlreadyAtTarget_ReturnsZeroSteps()
        {
            bool solved = VaccineSynthesisPuzzle.SolveVial(8, 5, 3, 6, 0, 2, 2, out var path);
            Assert.IsTrue(solved);
            Assert.AreEqual(0, path.Count);
        }

        [Test]
        public void TC07_4_SolveVial_ImpossibleTarget_ReturnsFalse()
        {
            bool solved = VaccineSynthesisPuzzle.SolveVial(8, 5, 3, 8, 0, 0, 4, out _);
            Assert.IsFalse(solved);
        }

        [TestCase(50, 50, 50, true)]
        [TestCase(0, 0, 0, true)]
        [TestCase(80, 80, 80, true)]
        [TestCase(85, 50, 50, false)]
        [TestCase(-1, 50, 50, false)]
        [TestCase(50, 81, 50, false)]
        [TestCase(50, 50, -5, false)]
        public void TC07_5_IsWithinThermalBounds_ValidatesRange(int x, int y, int z, bool expected)
        {
            Assert.AreEqual(expected, VaccineSynthesisPuzzle.IsWithinThermalBounds(new Vector3Int(x, y, z)));
        }

        [TestCase("item_vaccine_ultra", true)]
        [TestCase("ITEM_VACCINE_ULTRA", true)]
        [TestCase("Item_Vaccine_Ultra", true)]
        [TestCase("item_medkit", false)]
        [TestCase("item_vaccine", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void TC07_6_MasterVaccineId_StrictCaseInsensitiveMatch(string candidateId, bool expected)
        {
            bool isMatch = string.Equals(candidateId, MasterVaccineId, StringComparison.OrdinalIgnoreCase);
            Assert.AreEqual(expected, isMatch);
        }
    }
}
