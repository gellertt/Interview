using NUnit.Framework;
using StageControl.Core.Models;

namespace StageControl.UnitTests
{
    [TestFixture]
    public class CoordinateTransformerTests
    {
        [TestCase(100.0, 10.0, 1000)]
        [TestCase(100.0, 0.0, 0)]
        [TestCase(100.0, -5.0, -500)]
        [TestCase(10.5, 2.0, 21)]
        public void MmToSteps_CalculatesCorrectly(double stepsPerMm, double mm, int expectedSteps)
        {
            var transformer = new CoordinateTransformer(stepsPerMm);
            var result = transformer.MmToSteps(mm);
            Assert.That(result, Is.EqualTo(expectedSteps));
        }

        [TestCase(100.0, 1000, 10.0)]
        [TestCase(100.0, 0, 0.0)]
        [TestCase(100.0, -500, -5.0)]
        [TestCase(10.0, 25, 2.5)]
        public void StepsToMm_CalculatesCorrectly(double stepsPerMm, int steps, double expectedMm)
        {
            var transformer = new CoordinateTransformer(stepsPerMm);
            var result = transformer.StepsToMm(steps);
            Assert.That(result, Is.EqualTo(expectedMm).Within(0.0001));
        }
    }
}
