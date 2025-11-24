using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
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
        private readonly CoordinateTransformer _transformer;

        public IStage Stage => _stage;

        // Properties for UI binding
        public double XPosition => _transformer.ToMm(_stage.XAxis.Position);
        public double YPosition => _transformer.ToMm(_stage.YAxis.Position);
        public double ZPosition => _transformer.ToMm(_stage.ZAxis.Position);

        public int XSpeed
        {
            get => _stage.XAxis.Speed;
            set
            {
                _stage.XAxis.Speed = value;
                OnPropertyChanged();
            }
        }

        public int YSpeed
        {
            get => _stage.YAxis.Speed;
            set
            {
                _stage.YAxis.Speed = value;
                OnPropertyChanged();
            }
        }

        public int ZSpeed
        {
            get => _stage.ZAxis.Speed;
            set
            {
                _stage.ZAxis.Speed = value;
                OnPropertyChanged();
            }
        }

        // Commands
        public RelayCommand MoveToCommand { get; }

        public MainViewModel()
        {
            // Initialize with 100 steps per mm
            _transformer = new CoordinateTransformer(100);

            // Initialize motors
            var xMotor = new SimulatedMotor();
            var yMotor = new SimulatedMotor();
            var zMotor = new SimulatedMotor();

            _stage = new Stage(xMotor, yMotor, zMotor, _transformer);

            // Subscribe to events to update UI
            xMotor.PositionChanged += (s, e) => OnPropertyChanged(nameof(XPosition));
            yMotor.PositionChanged += (s, e) => OnPropertyChanged(nameof(YPosition));
            zMotor.PositionChanged += (s, e) => OnPropertyChanged(nameof(ZPosition));

            MoveToCommand = new RelayCommand(ExecuteMoveTo);
        }

        private void ExecuteMoveTo(object parameter)
        {
            if (parameter is Point point)
            {
                // Move X and Y based on click
                _stage.XAxis.MoveTo(_transformer.ToSteps(point.X));
                _stage.YAxis.MoveTo(_transformer.ToSteps(point.Y));
                // Z is not controlled by 2D click
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
