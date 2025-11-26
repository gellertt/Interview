using System;
using StageControl.Core.Enums;
using StageControl.Core.Interfaces;
using StageControl.Core.Models;

namespace StageControl.Core.Implementation
{
    public class Stage : IStage
    {
        private readonly IMotor _xAxis;
        private readonly IMotor _yAxis;
        private readonly IMotor _zAxis;
        private readonly CoordinateTransformer _transformerX;
        private readonly CoordinateTransformer _transformerY;
        private readonly CoordinateTransformer _transformerZ;
        private readonly StageConfig _config;

        public event EventHandler PositionChanged;

        public Stage(StageConfig config, Func<string, IMotor> motorFactory)
        {
            _config = config;

            // Initialize motors using factory
            _xAxis = motorFactory("X");
            _yAxis = motorFactory("Y");
            _zAxis = motorFactory("Z");

            // Initialize transformers
            _transformerX = new CoordinateTransformer(config.Axes["X"].StepsPerMm);
            _transformerY = new CoordinateTransformer(config.Axes["Y"].StepsPerMm);
            _transformerZ = new CoordinateTransformer(config.Axes["Z"].StepsPerMm);

            // Subscribe to motor events
            _xAxis.PositionChanged += (s, e) => PositionChanged?.Invoke(this, EventArgs.Empty);
            _yAxis.PositionChanged += (s, e) => PositionChanged?.Invoke(this, EventArgs.Empty);
            _zAxis.PositionChanged += (s, e) => PositionChanged?.Invoke(this, EventArgs.Empty);

            // Initialize Speed
            SetSpeed(Axis.X, config.Axes["X"].Speed);
            SetSpeed(Axis.Y, config.Axes["Y"].Speed);
            SetSpeed(Axis.Z, config.Axes["Z"].Speed);
        }

        public void MoveTo(double x, double y, double z)
        {
            // Check if all axes are homed
            if (!_xAxis.IsHomed || !_yAxis.IsHomed || !_zAxis.IsHomed)
            {
                // Optionally throw or just return. 
                // User requirement: "Move parancs nem adható ki úgy, hogy a tengely nincs lehome-olva."
                // Throwing exception is safer to indicate why it didn't move.
                throw new InvalidOperationException("All axes must be homed before moving.");
            }

            x = Math.Clamp(x, 0, _config.Axes["X"].LengthMm);
            y = Math.Clamp(y, 0, _config.Axes["Y"].LengthMm);
            z = Math.Clamp(z, 0, _config.Axes["Z"].LengthMm);

            int xSteps = _transformerX.MmToSteps(x);
            int ySteps = _transformerY.MmToSteps(y);
            int zSteps = _transformerZ.MmToSteps(z);

            _xAxis.MoveTo(xSteps);
            _yAxis.MoveTo(ySteps);
            _zAxis.MoveTo(zSteps);
        }

        public void Home()
        {
            _xAxis.Home();
            _yAxis.Home();
            _zAxis.Home();
        }

        public void Stop()
        {
            _xAxis.Stop();
            _yAxis.Stop();
            _zAxis.Stop();
        }

        public double GetPosition(Axis axis)
        {
            return axis switch
            {
                Axis.X => _transformerX.StepsToMm(_xAxis.Position),
                Axis.Y => _transformerY.StepsToMm(_yAxis.Position),
                Axis.Z => _transformerZ.StepsToMm(_zAxis.Position),
                _ => throw new ArgumentException("Invalid axis", nameof(axis))
            };
        }

        public void SetSpeed(Axis axis, double speedMmPerSec)
        {
            int stepsPerSec = axis switch
            {
                Axis.X => (int)(speedMmPerSec * _config.Axes["X"].StepsPerMm),
                Axis.Y => (int)(speedMmPerSec * _config.Axes["Y"].StepsPerMm),
                Axis.Z => (int)(speedMmPerSec * _config.Axes["Z"].StepsPerMm),
                _ => throw new ArgumentException("Invalid axis", nameof(axis))
            };

            // Ensure at least 1 step/sec if speed > 0
            if (speedMmPerSec > 0 && stepsPerSec == 0) stepsPerSec = 1;

            switch (axis)
            {
                case Axis.X: _xAxis.Speed = stepsPerSec; break;
                case Axis.Y: _yAxis.Speed = stepsPerSec; break;
                case Axis.Z: _zAxis.Speed = stepsPerSec; break;
            }
        }

        public double GetSpeed(Axis axis)
        {
            int stepsPerSec = axis switch
            {
                Axis.X => _xAxis.Speed,
                Axis.Y => _yAxis.Speed,
                Axis.Z => _zAxis.Speed,
                _ => throw new ArgumentException("Invalid axis", nameof(axis))
            };

            return axis switch
            {
                Axis.X => stepsPerSec / _config.Axes["X"].StepsPerMm,
                Axis.Y => stepsPerSec / _config.Axes["Y"].StepsPerMm,
                Axis.Z => stepsPerSec / _config.Axes["Z"].StepsPerMm,
                _ => throw new ArgumentException("Invalid axis", nameof(axis))
            };
        }

        public double GetAxisLimit(Axis axis)
        {
            return axis switch
            {
                Axis.X => _config.Axes["X"].LengthMm,
                Axis.Y => _config.Axes["Y"].LengthMm,
                Axis.Z => _config.Axes["Z"].LengthMm,
                _ => throw new ArgumentException("Invalid axis", nameof(axis))
            };
        }
    }
}
