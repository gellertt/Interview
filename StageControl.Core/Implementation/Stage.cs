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

        public void SetSpeed(Axis axis, int speed)
        {
            switch (axis)
            {
                case Axis.X: _xAxis.Speed = speed; break;
                case Axis.Y: _yAxis.Speed = speed; break;
                case Axis.Z: _zAxis.Speed = speed; break;
            }
        }

        public int GetSpeed(Axis axis)
        {
            return axis switch
            {
                Axis.X => _xAxis.Speed,
                Axis.Y => _yAxis.Speed,
                Axis.Z => _zAxis.Speed,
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
