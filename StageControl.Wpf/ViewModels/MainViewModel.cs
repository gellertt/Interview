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

        public int XSpeed
        {
            get => _stage.GetSpeed(Axis.X);
            set
            {
                _stage.SetSpeed(Axis.X, value);
                OnPropertyChanged();
            }
        }

        public int YSpeed
        {
            get => _stage.GetSpeed(Axis.Y);
            set
            {
                _stage.SetSpeed(Axis.Y, value);
                OnPropertyChanged();
            }
        }

        public int ZSpeed
        {
            get => _stage.GetSpeed(Axis.Z);
            set
            {
                _stage.SetSpeed(Axis.Z, value);
                OnPropertyChanged();
            }
        }

        // Commands
        public RelayCommand MoveToCommand { get; }
        public RelayCommand HomeCommand { get; }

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

            // Start SimulatedMotor servers
            // Assuming simulation is always on for this view model as per instructions
            foreach (var axis in config.Axes)
            {
                int initialPosition = axis.Value.Motor?.InitialPosition ?? 0;
                var motor = new SimulatedMotor(initialPosition);
                string ip = axis.Value.Ip ?? "127.0.0.1";
                motor.Start(ip, axis.Value.Port);
                _simulatedMotors.Add(motor);
            }

            // Initialize Stage with factory for TcpMotor
            _stage = new Stage(config, (axisId, cfg) =>
            {
                if (cfg.Axes.TryGetValue(axisId, out var axisConfig))
                {
                    var motorConfig = new TcpMotorConfig
                    {
                        Ip = axisConfig.Ip ?? "127.0.0.1",
                        Port = axisConfig.Port,
                        Speed = axisConfig.Motor?.Speed ?? 1000
                    };
                    return new TcpMotor(motorConfig);
                }
                throw new ArgumentException($"Axis {axisId} not found in config");
            });

            // Subscribe to events to update UI
            _stage.PositionChanged += (s, e) =>
            {
                OnPropertyChanged(nameof(XPosition));
                OnPropertyChanged(nameof(YPosition));
                OnPropertyChanged(nameof(ZPosition));
            };

            MoveToCommand = new RelayCommand(ExecuteMoveTo);
            HomeCommand = new RelayCommand(ExecuteHome);
        }

        private void ExecuteMoveTo(object parameter)
        {
            if (parameter is Point point)
            {
                try
                {
                    // Move X and Y based on click. Z remains current.
                    var currentZ = _stage.GetPosition(Axis.Z);
                    _stage.MoveTo(point.X, point.Y, currentZ);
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

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
