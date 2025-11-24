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
            IsHomed = false;
        }

        // Default constructor for backward compatibility or testing without config if needed
        public SimulatedMotor()
        {
            _targetPosition = _position;
            IsHomed = false;
        }

        public int Position => _position;

        public int TargetPosition => _targetPosition;

        public bool IsHomed { get; private set; }

        public int Speed
        {
            get => _speed;
            set => _speed = Math.Max(1, value); // Minimum speed 1 step/sec
        }

        private void StopCurrentMovement()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        public void MoveTo(int position)
        {
            if (!IsHomed)
            {
                throw new InvalidOperationException("Motor is not homed. Cannot move.");
            }

            MoveToInternal(position);
        }

        private void MoveToInternal(int position)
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
            MoveToInternal(0);

            // If we are already at 0, MoveToInternal returns immediately without starting a task.
            // In this case, we need to set IsHomed here.
            if (_position == 0)
            {
                IsHomed = true;
            }
        }

        public void Stop()
        {
            lock (_lock)
            {
                StopCurrentMovement();
                _targetPosition = _position; // Update target to current to reflect stop
            }
        }

        private async Task MoveLoop(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested && _position != _targetPosition)
                {
                    int direction = Math.Sign(_targetPosition - _position);
                    _position += direction;

                    PositionChanged?.Invoke(this, _position);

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
