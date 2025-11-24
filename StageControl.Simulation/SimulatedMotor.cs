using System;
using System.Threading;
using System.Threading.Tasks;
using StageControl.Core.Interfaces;
using StageControl.Core.Models;

namespace StageControl.Simulation
{
    public class SimulatedMotor : IMotor
    {
        private int _position;
        private int _targetPosition;
        private int _speed = 1000; // Steps per second
        private CancellationTokenSource _cts;
        private readonly object _lock = new object();

        public int Position
        {
            get => _position;
            private set
            {
                if (_position != value)
                {
                    _position = value;
                    PositionChanged?.Invoke(this, _position);
                }
            }
        }

        public int TargetPosition => _targetPosition;

        public int Speed
        {
            get => _speed;
            set => _speed = Math.Max(1, value); // Minimum speed 1 step/sec
        }

        public event EventHandler<int> PositionChanged;

        public SimulatedMotor(string axisId, AppConfig config)
        {
            if (config?.Axes != null && config.Axes.TryGetValue(axisId, out var axisConfig) && axisConfig.Motor != null)
            {
                Speed = axisConfig.Motor.Speed;

                if (axisConfig.Motor.InitialPosition < 0)
                {
                    var random = new Random();
                    _position = random.Next(0, 1001);
                }
                else
                {
                    _position = axisConfig.Motor.InitialPosition;
                }
                _targetPosition = _position;
            }
        }

        // Default constructor for backward compatibility or testing without config if needed, 
        // though the requirement implies config usage. Keeping it simple for now.
        public SimulatedMotor()
        {
            _targetPosition = _position;
        }

        public void MoveTo(int position)
        {
            lock (_lock)
            {
                _targetPosition = position;
                StopCurrentMovement();

                if (_position == _targetPosition) return;

                _cts = new CancellationTokenSource();
                Task.Run(() => MoveLoop(_cts.Token));
            }
        }

        public void Home()
        {
            MoveTo(0);
        }

        public void Stop()
        {
            lock (_lock)
            {
                StopCurrentMovement();
                _targetPosition = _position; // Update target to current to reflect stop
            }
        }

        private void StopCurrentMovement()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        private async Task MoveLoop(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested && _position != _targetPosition)
                {
                    int direction = Math.Sign(_targetPosition - _position);
                    Position += direction;

                    // Calculate delay based on speed
                    int delay = 1000 / _speed;
                    if (delay < 1) delay = 1;

                    await Task.Delay(delay, token);
                }
            }
            catch (TaskCanceledException)
            {
                // Movement stopped
            }
        }
    }
}
