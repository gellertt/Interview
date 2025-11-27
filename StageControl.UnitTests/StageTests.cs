using Moq;
using NUnit.Framework;
using StageControl.Core.Enums;
using StageControl.Core.Implementation;
using StageControl.Core.Interfaces;
using StageControl.Core.Models;
using System;
using System.Collections.Generic;

namespace StageControl.UnitTests
{
    [TestFixture]
    public class StageTests
    {
        private Mock<IMotor> _mockX;
        private Mock<IMotor> _mockY;
        private Mock<IMotor> _mockZ;
        private StageConfig _config;
        private Stage _stage;

        [SetUp]
        public void Setup()
        {
            _mockX = new Mock<IMotor>();
            _mockY = new Mock<IMotor>();
            _mockZ = new Mock<IMotor>();

            _config = new StageConfig
            {
                Axes = new Dictionary<string, StageAxisConfig>
                {
                    { "X", new StageAxisConfig { StepsPerMm = 100, LengthMm = 100, Speed = 10 } },
                    { "Y", new StageAxisConfig { StepsPerMm = 100, LengthMm = 100, Speed = 10 } },
                    { "Z", new StageAxisConfig { StepsPerMm = 100, LengthMm = 100, Speed = 10 } }
                }
            };

            _stage = new Stage(_config, axis =>
            {
                return axis switch
                {
                    "X" => _mockX.Object,
                    "Y" => _mockY.Object,
                    "Z" => _mockZ.Object,
                    _ => throw new ArgumentException("Invalid axis")
                };
            });
        }

        [Test]
        public void MoveTo_ThrowsIfNotHomed()
        {
            _mockX.Setup(m => m.IsHomed).Returns(false);
            _mockY.Setup(m => m.IsHomed).Returns(true);
            _mockZ.Setup(m => m.IsHomed).Returns(true);

            Assert.Throws<InvalidOperationException>(() => _stage.MoveTo(10, 10, 10));
        }

        [Test]
        public void MoveTo_MovesMotorsToCorrectSteps()
        {
            _mockX.Setup(m => m.IsHomed).Returns(true);
            _mockY.Setup(m => m.IsHomed).Returns(true);
            _mockZ.Setup(m => m.IsHomed).Returns(true);

            _stage.MoveTo(10, 20, 30);

            _mockX.Verify(m => m.MoveTo(1000), Times.Once); // 10mm * 100 steps/mm
            _mockY.Verify(m => m.MoveTo(2000), Times.Once); // 20mm * 100 steps/mm
            _mockZ.Verify(m => m.MoveTo(3000), Times.Once); // 30mm * 100 steps/mm
        }

        [Test]
        public void MoveTo_ClampsToLimits()
        {
            _mockX.Setup(m => m.IsHomed).Returns(true);
            _mockY.Setup(m => m.IsHomed).Returns(true);
            _mockZ.Setup(m => m.IsHomed).Returns(true);

            _stage.MoveTo(150, -10, 50); // X > 100, Y < 0

            _mockX.Verify(m => m.MoveTo(10000), Times.Once); // Clamped to 100mm -> 10000 steps
            _mockY.Verify(m => m.MoveTo(0), Times.Once);     // Clamped to 0mm -> 0 steps
            _mockZ.Verify(m => m.MoveTo(5000), Times.Once);
        }

        [Test]
        public void SetSpeed_SetsMotorSpeedCorrectly()
        {
            _stage.SetSpeed(Axis.X, 50); // 50 mm/s

            _mockX.VerifySet(m => m.Speed = 5000); // 50 * 100 = 5000 steps/s
        }

        [Test]
        public void GetPosition_ReturnsCorrectMm()
        {
            _mockX.Setup(m => m.Position).Returns(500); // 500 steps

            var position = _stage.GetPosition(Axis.X);

            Assert.That(position, Is.EqualTo(5.0)); // 500 / 100 = 5.0 mm
        }
    }
}
