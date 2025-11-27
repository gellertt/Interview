using System;
namespace StageControl.Simulation
{
    public class MotorPhysics : IDisposable
    {
        private const int StepSize = 20;
        private const int SnapDistance = StepSize / 2;
        private readonly object _lock = new();
        private readonly string _axisName;

        private int _position;
        private int _targetPosition;
        private int _speed = 20;
        private CancellationTokenSource? _physicsCts;
        private long _activeCommandId;
        private string _activeCommandName = "";

        public event EventHandler<int>? PositionChanged;
        public event EventHandler<string>? StatusMessage;

        public int Position => _position;
        public int TargetPosition => _targetPosition;
        public bool IsHomed { get; private set; }

        public int Speed
        {
            get => _speed;
            set => _speed = Math.Max(1, value);
        }

        public MotorPhysics(string axisName, int initialPosition)
        {
            _axisName = axisName;
            if (initialPosition < 0)
            {
                var random = new Random();
                _position = random.Next(0, 201);
            }
            else
            {
                _position = initialPosition;
            }
            _targetPosition = _position;
            IsHomed = false;
        }

        public void Start()
        {
            StopPhysics();
            _physicsCts = new CancellationTokenSource();
            Task.Factory.StartNew(() => PhysicsLoop(_physicsCts.Token),
                _physicsCts.Token,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }

        public void StopPhysics()
        {
            _physicsCts?.Cancel();
            _physicsCts?.Dispose();
            _physicsCts = null;
        }

        public void Dispose()
        {
            StopPhysics();
        }

        public void MoveTo(int position, long cmdId)
        {
            if (!IsHomed)
            {
                throw new InvalidOperationException("Motor is not homed. Cannot move.");
            }

            lock (_lock)
            {
                if (_position != _targetPosition)
                {
                    StatusMessage?.Invoke(this, $"{_activeCommandId}-{_activeCommandName}:INTERRUPTED");
                }
                _targetPosition = position;
                _activeCommandId = cmdId;
                _activeCommandName = "MOVE";
            }
        }

        public void Home(long cmdId)
        {
            lock (_lock)
            {
                if (_position != _targetPosition)
                {
                    StatusMessage?.Invoke(this, $"{_activeCommandId}-{_activeCommandName}:INTERRUPTED");
                }
                _targetPosition = 0;
                _activeCommandId = cmdId;
                _activeCommandName = "HOME";

                if (_position == 0)
                {
                    IsHomed = true;
                    StatusMessage?.Invoke(this, $"{_activeCommandId}-{_activeCommandName}:COMPLETED");
                }
            }
        }

        public void Stop(long cmdId)
        {
            lock (_lock)
            {
                if (_position != _targetPosition)
                {
                    _targetPosition = _position;
                    StatusMessage?.Invoke(this, $"{_activeCommandId}-{_activeCommandName}:STOPPED");
                }
            }
        }

        private void PhysicsLoop(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    bool moved = false;
                    int currentPos;
                    int targetPos;

                    lock (_lock)
                    {
                        currentPos = _position;
                        targetPos = _targetPosition;
                    }

                    if (currentPos != targetPos)
                    {
                        int distance = Math.Abs(targetPos - currentPos);
                        if (distance <= SnapDistance)
                        {
                            currentPos = targetPos;
                        }
                        else
                        {
                            int direction = Math.Sign(targetPos - currentPos);
                            currentPos += direction * StepSize;
                        }

                        if (currentPos < 0) currentPos = 0;

                        moved = true;

                        lock (_lock)
                        {
                            _position = currentPos;
                            if (_position == _targetPosition)
                            {
                                if (!IsHomed && _position == 0)
                                {
                                    IsHomed = true;
                                }
                                StatusMessage?.Invoke(this, $"{_activeCommandId}-{_activeCommandName}:COMPLETED");
                            }
                        }
                        PositionChanged?.Invoke(this, currentPos);
                    }

                    int delay = (1000 * StepSize) / _speed;
                    if (delay < 1) delay = 1;

                    if (!moved) delay = 10;

                    Thread.Sleep(delay);
                }
            }
            catch (TaskCanceledException) { }
        }
    }
}
