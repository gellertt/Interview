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
        private readonly List<SimulatedMotor> _simulatedMotors = [];

        public IStage Stage => _stage;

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

        public double StageDisplayWidth => StageWidthMm * Scale;
        public double StageDisplayHeight => StageHeightMm * Scale;

        public double StageLeft => (ViewWidth / 2) - (XPosition * Scale);
        public double StageTop => (ViewHeight / 2) - (YPosition * Scale);

        public RelayCommand MoveToCommand { get; }
        public RelayCommand HomeCommand { get; }
        public RelayCommand MoveRelativeCommand { get; }
        public RelayCommand MoveAbsoluteCommand { get; }
        public RelayCommand StopAllCommand { get; }

        public MainViewModel()
        {
            var configPath = "config.json";
            if (!File.Exists(configPath))
            {
                throw new FileNotFoundException("Configuration file not found.", configPath);
            }

            var json = File.ReadAllText(configPath);
            var config = JsonConvert.DeserializeObject<AppConfig>(json) ?? throw new InvalidOperationException("Failed to load configuration.");

            var stageConfig = new StageConfig
            {
                Axes = new Dictionary<string, StageAxisConfig>()
            };

            if (config.Axes != null)
            {
                foreach (var axis in config.Axes)
                {
                    stageConfig.Axes.Add(axis.Key, new StageAxisConfig
                    {
                        StepsPerMm = axis.Value.StepsPerMm,
                        LengthMm = axis.Value.LengthMm,
                        Speed = axis.Value.Speed
                    });
                }
            }

            if (config.Axes != null)
            {
                foreach (var axis in config.Axes)
                {
                    int initialPosition = axis.Value.Motor?.InitialPosition ?? 0;
                    var motor = new SimulatedMotor(axis.Key, initialPosition);
                    string ip = axis.Value.Ip ?? "127.0.0.1";
                    motor.Start(ip, axis.Value.Port);
                    _simulatedMotors.Add(motor);
                }
            }

            _stage = new Stage(stageConfig, (axisId) =>
            {
                if (config.Axes != null && config.Axes.TryGetValue(axisId, out var axisConfig))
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

            StageWidthMm = _stage.GetAxisLimit(Axis.X);
            StageHeightMm = _stage.GetAxisLimit(Axis.Y);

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
                double scaleX = ViewWidth / (StageWidthMm * 2);
                double scaleY = ViewHeight / (StageHeightMm * 2);
                Scale = Math.Min(scaleX, scaleY);
            }
            else
            {
                Scale = 1;
            }
            OnPropertyChanged(nameof(StageDisplayWidth));
            OnPropertyChanged(nameof(StageDisplayHeight));
            OnPropertyChanged(nameof(StageLeft));
            OnPropertyChanged(nameof(StageTop));
        }

        private void ExecuteMoveTo(object? parameter)
        {
            if (parameter is Point clickPoint)
            {
                try
                {
                    var (targetX, targetY) = CalculateTargetPosition(clickPoint);
                    var currentZ = _stage.GetPosition(Axis.Z);
                    _stage.MoveTo(targetX, targetY, currentZ);
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show(ex.Message, "Move Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private (double x, double y) CalculateTargetPosition(Point clickPoint)
        {
            double centerX = ViewWidth / 2;
            double centerY = ViewHeight / 2;

            double deltaX = (clickPoint.X - centerX) / Scale;
            double deltaY = (clickPoint.Y - centerY) / Scale;

            return (XPosition + deltaX, YPosition + deltaY);
        }

        private void ExecuteHome(object? parameter)
        {
            _stage.Home();
        }

        private void ExecuteStopAll(object? parameter)
        {
            _stage.Stop();
        }

        private void ExecuteMoveRelative(object? parameter)
        {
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

        private void ExecuteMoveAbsolute(object? parameter)
        {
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

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
