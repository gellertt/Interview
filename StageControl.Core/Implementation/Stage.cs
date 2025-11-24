using System;
using StageControl.Core.Interfaces;
using StageControl.Core.Models;

namespace StageControl.Core.Implementation
{
    public class Stage : IStage
    {
        private readonly CoordinateTransformer _transformerX;
        private readonly CoordinateTransformer _transformerY;
        private readonly CoordinateTransformer _transformerZ;

        private readonly IMotor _xAxis;
        private readonly IMotor _yAxis;
        private readonly IMotor _zAxis;

        public event EventHandler PositionChanged;

        public Stage(AppConfig config, Func<string, AppConfig, IMotor> motorFactory)
        {
            // Initialize motors using factory and config
            _xAxis = motorFactory("X", config);
            _yAxis = motorFactory("Y", config);
            _zAxis = motorFactory("Z", config);

            // Initialize transformers based on config
            _transformerX = new CoordinateTransformer(config.Axes["X"].StepsPerMm);
            _transformerY = new CoordinateTransformer(config.Axes["Y"].StepsPerMm);
            _transformerZ = new CoordinateTransformer(config.Axes["Z"].StepsPerMm);

            // Subscribe to motor events
            _xAxis.PositionChanged += OnMotorPositionChanged;
            _yAxis.PositionChanged += OnMotorPositionChanged;
            _zAxis.PositionChanged += OnMotorPositionChanged;
        }

        private void OnMotorPositionChanged(object sender, int e)
        {
            PositionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void MoveTo(double x, double y, double z)
        {
            _xAxis.MoveTo(_transformerX.ToSteps(x));
            _yAxis.MoveTo(_transformerY.ToSteps(y));
            _zAxis.MoveTo(_transformerZ.ToSteps(z));
        }

        public void Home()
        {
            _xAxis.Home();
            _yAxis.Home();
            _zAxis.Home();
        }

        public (double X, double Y, double Z) GetPosition()
        {
            return (
                _transformerX.ToMm(_xAxis.Position),
                _transformerY.ToMm(_yAxis.Position),
                _transformerZ.ToMm(_zAxis.Position)
            );
        }

        public void SetSpeed(string axis, int speed)
        {
            switch (axis.ToUpper())
            {
                case "X": _xAxis.Speed = speed; break;
                case "Y": _yAxis.Speed = speed; break;
                case "Z": _zAxis.Speed = speed; break;
            }
        }

        public int GetSpeed(string axis)
        {
            return axis.ToUpper() switch
            {
                "X" => _xAxis.Speed,
                "Y" => _yAxis.Speed,
                "Z" => _zAxis.Speed,
                _ => 0
            };
        }
    }
}
