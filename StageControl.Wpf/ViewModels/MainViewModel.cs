using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using Newtonsoft.Json;
using StageControl.Core.Enums;
using StageControl.Core.Implementation;
using StageControl.Core.Interfaces;
using StageControl.Core.Models;
using StageControl.Simulation;
using StageControl.Wpf.Utilities;

namespace StageControl.Wpf.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly IStage _stage;
        private readonly System.Collections.Generic.List<SimulatedMotor> _simulatedMotors = new System.Collections.Generic.List<SimulatedMotor>();

        public IStage Stage => _stage;

        // Properties for UI binding
        public double XPosition => _stage.GetPosition(Axis.X);
        public double YPosition => _stage.GetPosition(Axis.Y);
        public double ZPosition => _stage.GetPosition(Axis.Z);

        public double XSpeed
        {
            get => _stage.GetSpeed(Axis.X);
            set
            {
                _stage.SetSpeed(Axis.X, value);
                OnPropertyChanged();
            }
        }

        public double YSpeed
        {
            get => _stage.GetSpeed(Axis.Y);
            set
            {
                _stage.SetSpeed(Axis.Y, value);
                OnPropertyChanged();
            }
        }

        public double ZSpeed
        {
            get => _stage.GetSpeed(Axis.Z);
            set
            {
                _stage.SetSpeed(Axis.Z, value);
                OnPropertyChanged();
            }
        }

        // Stage Dimensions
        private double _stageWidthMm;
        public double StageWidthMm
        {
            get => _stageWidthMm;
            set
            {
                _stageWidthMm = value;
                OnPropertyChanged();
                RecalculateScale();
            }
        }

        private double _stageHeightMm;
        public double StageHeightMm
        {
            get => _stageHeightMm;
            set
            {
                _stageHeightMm = value;
                OnPropertyChanged();
                RecalculateScale();
            }
        }

        // View Dimensions
        private double _viewWidth;
        public double ViewWidth
        {
            get => _viewWidth;
            set
            {
                _viewWidth = value;
                OnPropertyChanged();
                RecalculateScale();
            }
        }

        private double _viewHeight;
        public double ViewHeight
        {
            get => _viewHeight;
            set
            {
                _viewHeight = value;
                OnPropertyChanged();
                RecalculateScale();
            }
        }

        // Scale
        private double _scale;
        public double Scale
        {
            get => _scale;
            private set
            {
                _scale = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StageDisplayWidth));
                OnPropertyChanged(nameof(StageDisplayHeight));
                OnPropertyChanged(nameof(StageLeft));
                OnPropertyChanged(nameof(StageTop));
            }
        }

        // Computed UI Properties
        public double StageDisplayWidth => StageWidthMm * Scale;
        public double StageDisplayHeight => StageHeightMm * Scale;

        public double StageLeft => (ViewWidth / 2) - (XPosition * Scale);
        public double StageTop => (ViewHeight / 2) - (YPosition * Scale);

        // Relative Move Step Sizes
        private double _xStepSize = 10.0;
        public double XStepSize
        {
            get => _xStepSize;
            set { _xStepSize = value; OnPropertyChanged(); }
        }

        private double _yStepSize = 10.0;
        public double YStepSize
        {
            get => _yStepSize;
            set { _yStepSize = value; OnPropertyChanged(); }
        }

        private double _zStepSize = 10.0;
        public double ZStepSize
        {
            get => _zStepSize;
            set { _zStepSize = value; OnPropertyChanged(); }
        }

        // Absolute Move Targets
        private double _xTargetPosition;
        public double XTargetPosition
        {
            get => _xTargetPosition;
            set { _xTargetPosition = value; OnPropertyChanged(); }
        }

        private double _yTargetPosition;
        public double YTargetPosition
        {
            get => _yTargetPosition;
            set { _yTargetPosition = value; OnPropertyChanged(); }
        }

        private double _zTargetPosition;
        public double ZTargetPosition
        {
            get => _zTargetPosition;
            set { _zTargetPosition = value; OnPropertyChanged(); }
        }

        // Commands
        public RelayCommand MoveToCommand { get; }
        public RelayCommand HomeCommand { get; }
        public RelayCommand MoveRelativeCommand { get; }
        public RelayCommand MoveAbsoluteCommand { get; }
        public RelayCommand StopAllCommand { get; }

        public MainViewModel()
        {
            // Load configuration
            var configPath = "config.json";
            if (!File.Exists(configPath))
            {
                throw new FileNotFoundException("Configuration file not found.", configPath);
            }

            var json = File.ReadAllText(configPath);
            var config = JsonConvert.DeserializeObject<AppConfig>(json);

            // Map AppConfig to StageConfig
            // Map AppConfig to StageConfig
            var stageConfig = new StageConfig
            {
                Axes = new Dictionary<string, StageAxisConfig>()
            };

            foreach (var axis in config.Axes)
            {
                stageConfig.Axes.Add(axis.Key, new StageAxisConfig
                {
                    StepsPerMm = axis.Value.StepsPerMm,
                    LengthMm = axis.Value.LengthMm,
                    Speed = axis.Value.Speed
                });
            }

            // Start SimulatedMotor servers
            // Assuming simulation is always on for this view model as per instructions
            foreach (var axis in config.Axes)
            {
                int initialPosition = axis.Value.Motor?.InitialPosition ?? 0;
                var motor = new SimulatedMotor(axis.Key, initialPosition);
                string ip = axis.Value.Ip ?? "127.0.0.1";
                motor.Start(ip, axis.Value.Port);
                _simulatedMotors.Add(motor);
            }

            // Initialize Stage with factory for TcpMotor
            _stage = new Stage(stageConfig, (axisId) =>
            {
                if (config.Axes.TryGetValue(axisId, out var axisConfig))
                {
                    var motorConfig = new TcpMotorConfig
                    {
                        Ip = axisConfig.Ip ?? "127.0.0.1",
                        Port = axisConfig.Port
                    };
                    return new TcpMotor(motorConfig);
                }
                throw new ArgumentException($"Axis {axisId} not found in config");
            });

            // Set Stage Dimensions from Stage instance
            StageWidthMm = _stage.GetAxisLimit(Axis.X);
            StageHeightMm = _stage.GetAxisLimit(Axis.Y);

            // Subscribe to events to update UI
            _stage.PositionChanged += (s, e) =>
            {
                OnPropertyChanged(nameof(XPosition));
                OnPropertyChanged(nameof(YPosition));
                OnPropertyChanged(nameof(ZPosition));
                OnPropertyChanged(nameof(StageLeft));
                OnPropertyChanged(nameof(StageTop));
            };

            MoveToCommand = new RelayCommand(ExecuteMoveTo);
            HomeCommand = new RelayCommand(ExecuteHome);
            MoveRelativeCommand = new RelayCommand(ExecuteMoveRelative);
            MoveAbsoluteCommand = new RelayCommand(ExecuteMoveAbsolute);
            StopAllCommand = new RelayCommand(ExecuteStopAll);
        }

        private void RecalculateScale()
        {
            if (StageWidthMm > 0 && StageHeightMm > 0)
            {
                // The factor of 2 ensures the stage can move fully across the crosshair (from corner to corner) while staying within view.
                double scaleX = ViewWidth / (StageWidthMm * 2);
                double scaleY = ViewHeight / (StageHeightMm * 2);
                Scale = Math.Min(scaleX, scaleY);
            }
            else
            {
                Scale = 1;
            }
            // Trigger updates for dependent properties
            OnPropertyChanged(nameof(StageDisplayWidth));
            OnPropertyChanged(nameof(StageDisplayHeight));
            OnPropertyChanged(nameof(StageLeft));
            OnPropertyChanged(nameof(StageTop));
        }

        private void ExecuteMoveTo(object parameter)
        {
            if (parameter is Point clickPoint)
            {
                try
                {
                    // Logic: TargetX = CurrentX + (ClickX - CenterX) / Scale
                    // Logic: TargetY = CurrentY + (ClickY - CenterY) / Scale
                    // CenterX is ViewWidth / 2, CenterY is ViewHeight / 2

                    double centerX = ViewWidth / 2;
                    double centerY = ViewHeight / 2;

                    double deltaX = (clickPoint.X - centerX) / Scale;
                    double deltaY = (clickPoint.Y - centerY) / Scale;

                    // Assuming +Y is Down for both Screen and Motor.
                    // If Motor +Y is Up, we would need to invert deltaY.
                    // Standard WPF is +Y Down. Standard CNC/Stage usually +Y Up or Away.
                    // User said: "Assuming +Y is Down for both Screen and Motor, otherwise invert".
                    // I will stick to the user's assumption: +Y is Down for both.

                    double targetX = XPosition + deltaX;
                    double targetY = YPosition + deltaY;

                    var currentZ = _stage.GetPosition(Axis.Z);
                    _stage.MoveTo(targetX, targetY, currentZ);
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show(ex.Message, "Move Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void ExecuteHome(object parameter)
        {
            _stage.Home();
        }

        private void ExecuteStopAll(object parameter)
        {
            _stage.Stop();
        }

        private void ExecuteMoveRelative(object parameter)
        {
            // Parameter format: "AxisName:Direction" e.g. "X:+", "Y:-"
            if (parameter is string commandParam)
            {
                var parts = commandParam.Split(':');
                if (parts.Length == 2)
                {
                    string axisName = parts[0];
                    string direction = parts[1];
                    double step = 0;

                    if (axisName == "X") step = XStepSize;
                    else if (axisName == "Y") step = YStepSize;
                    else if (axisName == "Z") step = ZStepSize;

                    double delta = direction == "+" ? step : -step;

                    try
                    {
                        double currentX = _stage.GetPosition(Axis.X);
                        double currentY = _stage.GetPosition(Axis.Y);
                        double currentZ = _stage.GetPosition(Axis.Z);

                        if (axisName == "X") _stage.MoveTo(currentX + delta, currentY, currentZ);
                        else if (axisName == "Y") _stage.MoveTo(currentX, currentY + delta, currentZ);
                        else if (axisName == "Z") _stage.MoveTo(currentX, currentY, currentZ + delta);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "Move Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
        }

        private void ExecuteMoveAbsolute(object parameter)
        {
            // Parameter is AxisName e.g. "X"
            if (parameter is string axisName)
            {
                try
                {
                    double currentX = _stage.GetPosition(Axis.X);
                    double currentY = _stage.GetPosition(Axis.Y);
                    double currentZ = _stage.GetPosition(Axis.Z);

                    if (axisName == "X") _stage.MoveTo(XTargetPosition, currentY, currentZ);
                    else if (axisName == "Y") _stage.MoveTo(currentX, YTargetPosition, currentZ);
                    else if (axisName == "Z") _stage.MoveTo(currentX, currentY, ZTargetPosition);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Move Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
