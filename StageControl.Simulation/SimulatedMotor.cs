using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace StageControl.Simulation
{
    public class SimulatedMotor : IDisposable
    {
        private int _position;
        private int _targetPosition;
        private int _speed = 1000; // Steps per second
        private const int StepSize = 20;
        private const int SnapDistance = StepSize / 2;
        private readonly object _lock = new object();
        private readonly string _axisName;
        private TcpListener? _listener;
        private CancellationTokenSource? _serverCts;
        private CancellationTokenSource? _physicsCts;

        private long _nextCommandId = 1;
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

        public SimulatedMotor(string axisName, int initialPosition)
        {
            if (initialPosition < 0)
            {
                var random = new Random();
                _position = random.Next(0, 1001);
            }
            else
            {
                _position = initialPosition;
            }
            _targetPosition = _position;
            IsHomed = false;
            _axisName = axisName;
        }

        public void Start(string ip, int port)
        {
            StopServer(); // Ensure previous instances are stopped

            _serverCts = new CancellationTokenSource();
            _physicsCts = new CancellationTokenSource();

            IPAddress ipAddress = IPAddress.Parse(ip);
            _listener = new TcpListener(ipAddress, port);
            _listener.Start();

            // Start Server Loop (LongRunning)
            Task.Factory.StartNew(() => AcceptClientsAsync(_serverCts.Token),
                _serverCts.Token,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);

            // Start Physics Loop (LongRunning)
            Task.Factory.StartNew(() => PhysicsLoop(_physicsCts.Token),
                _physicsCts.Token,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }

        public void StopServer()
        {
            _serverCts?.Cancel();
            _physicsCts?.Cancel();
            _listener?.Stop();
        }

        public void Dispose()
        {
            StopServer();
            _serverCts?.Dispose();
            _physicsCts?.Dispose();
        }

        private async Task AcceptClientsAsync(CancellationToken token)
        {
            if (_listener == null) return;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var client = await _listener.AcceptTcpClientAsync();
                    // HandleClientAsync is I/O bound, fine on ThreadPool
                    _ = Task.Run(() => HandleClientAsync(client, token));
                }
            }
            catch (ObjectDisposedException) { }
            catch (Exception ex)
            {
                Console.WriteLine($"Server error: {ex.Message}");
            }
        }

        private async Task HandleClientAsync(TcpClient client, CancellationToken token)
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new System.IO.StreamReader(stream, Encoding.UTF8))
            using (var writer = new System.IO.StreamWriter(stream, Encoding.UTF8) { AutoFlush = true })
            {
                // Subscribe to events
                EventHandler<int> posHandler = async (s, p) =>
                {
                    try { await writer.WriteLineAsync($"POS:{p}"); } catch { }
                };
                EventHandler<string> statusHandler = async (s, msg) =>
                {
                    try { await writer.WriteLineAsync($"STATUS:{msg}"); } catch { }
                };

                PositionChanged += posHandler;
                StatusMessage += statusHandler;

                try
                {
                    while (!token.IsCancellationRequested && client.Connected)
                    {
                        var line = await reader.ReadLineAsync();
                        if (line == null) break;

                        string response = ProcessCommand(line);
                        await writer.WriteLineAsync(response);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Client error: {ex.Message}");
                }
                finally
                {
                    PositionChanged -= posHandler;
                    StatusMessage -= statusHandler;
                }
            }
        }

        private string ProcessCommand(string command)
        {
            long cmdId = _nextCommandId++;
            string cmdName = command.Split(':')[0];

            try
            {
                if (command.StartsWith("MOVE:"))
                {
                    if (!int.TryParse(command.Substring(5), out int pos))
                        return $"STATUS:{cmdId}-MOVE:ERROR:Invalid position format";

                    MoveTo(pos, cmdId);
                    return $"STATUS:{cmdId}-MOVE:OK";
                }
                else if (command == "HOME")
                {
                    Home(cmdId);
                    return $"STATUS:{cmdId}-HOME:OK";
                }
                else if (command == "STOP")
                {
                    Stop(cmdId);
                    return $"STATUS:{cmdId}-STOP:OK";
                }
                else if (command == "GETPOS")
                {
                    PositionChanged?.Invoke(this, _position);
                    return $"STATUS:{cmdId}-GETPOS:OK";
                }
                else if (command.StartsWith("SET_SPEED:"))
                {
                    if (!int.TryParse(command.Substring(10), out int speed))
                        return $"STATUS:{cmdId}-SET_SPEED:ERROR:Invalid speed format";

                    Speed = speed;
                    return $"STATUS:{cmdId}-SET_SPEED:OK";
                }
                else
                {
                    return $"STATUS:{cmdId}-UNKNOWN:ERROR:Unknown command";
                }
            }
            catch (Exception ex)
            {
                return $"STATUS:{cmdId}-{cmdName}:ERROR:{ex.Message}";
            }
        }

        private void MoveTo(int position, long cmdId)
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

        private void Home(long cmdId)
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

        private void Stop(long cmdId)
        {
            lock (_lock)
            {
                if (_position != _targetPosition)
                {
                    _targetPosition = _position;
                    StatusMessage?.Invoke(this, $"{_activeCommandId}-{_activeCommandName}:STOPPED");
                }
                // Stop command itself doesn't really have a "duration", so it's instantly OK.
            }
        }

        private async Task PhysicsLoop(CancellationToken token)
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

                        // Ensure non-negative
                        if (currentPos < 0) currentPos = 0;

                        moved = true;

                        lock (_lock)
                        {
                            _position = currentPos;
                            // Check if we just reached the target
                            if (_position == _targetPosition)
                            {
                                // If we were homing (target 0 and not homed), set homed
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
                    //await Task.Delay(delay, token);
                }
            }
            catch (TaskCanceledException) { }
        }
    }
}
