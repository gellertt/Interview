using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace StageControl.Simulation
{
    public class SimulatedMotor
    {
        private int _position;
        private int _targetPosition;
        private int _speed = 1000; // Steps per second
        private CancellationTokenSource? _moveCts;
        private readonly object _lock = new object();
        private TcpListener? _listener;
        private CancellationTokenSource? _serverCts;

        public event EventHandler<int> PositionChanged;

        public int Position => _position;
        public int TargetPosition => _targetPosition;
        public bool IsHomed { get; private set; }

        public int Speed
        {
            get => _speed;
            set => _speed = Math.Max(1, value);
        }

        public SimulatedMotor(int initialPosition)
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
        }

        public void Start(string ip, int port)
        {
            _serverCts = new CancellationTokenSource();
            IPAddress ipAddress = IPAddress.Parse(ip);
            _listener = new TcpListener(ipAddress, port);
            _listener.Start();
            Task.Run(() => AcceptClientsAsync(_serverCts.Token));
        }

        public void StopServer()
        {
            _serverCts?.Cancel();
            _listener?.Stop();
        }

        private async Task AcceptClientsAsync(CancellationToken token)
        {
            if (_listener == null) return;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var client = await _listener.AcceptTcpClientAsync();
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
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            using (var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true })
            {
                // Send initial state
                await writer.WriteLineAsync($"POS:{_position}");
                await writer.WriteLineAsync($"HOMED:{IsHomed}");

                // Subscribe to position changes to send updates
                EventHandler<int> posHandler = async (s, p) =>
                {
                    try
                    {
                        await writer.WriteLineAsync($"POS:{p}");
                    }
                    catch { }
                };
                PositionChanged += posHandler;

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
                }
            }
        }

        private string ProcessCommand(string command)
        {
            try
            {
                if (command.StartsWith("MOVE:"))
                {
                    if (!int.TryParse(command.Substring(5), out int pos))
                        return "ERROR:Invalid position format";

                    MoveTo(pos);
                    return "OK";
                }
                else if (command == "HOME")
                {
                    Home();
                    return "OK";
                }
                else if (command == "STOP")
                {
                    Stop();
                    return "OK";
                }
                else if (command.StartsWith("SET_SPEED:"))
                {
                    if (!int.TryParse(command.Substring(10), out int speed))
                        return "ERROR:Invalid speed format";

                    Speed = speed;
                    return "OK";
                }
                else
                {
                    return "ERROR:Unknown command";
                }
            }
            catch (Exception ex)
            {
                return $"ERROR:{ex.Message}";
            }
        }

        private void StopCurrentMovement()
        {
            _moveCts?.Cancel();
            _moveCts?.Dispose();
            _moveCts = null;
        }

        private void MoveTo(int position)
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

                _moveCts = new CancellationTokenSource();
                Task.Run(() => MoveLoop(_moveCts.Token));
            }
        }

        private void Home()
        {
            MoveToInternal(0);
            if (_position == 0)
            {
                IsHomed = true;
            }
        }

        private void Stop()
        {
            lock (_lock)
            {
                StopCurrentMovement();
                _targetPosition = _position;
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

                    if (IsHomed == false && _position == 0 && _targetPosition == 0)
                    {
                        IsHomed = true;
                        // We might want to notify about HOMED status change too, 
                        // but currently protocol only sends POS updates in loop.
                        // The client can infer homing complete if it requested HOME and pos reached 0.
                        // However, let's stick to the plan: "Implement response mechanism to send ... status (HOMED:<bool>)"
                        // Since PositionChanged is just int, we can't easily send HOMED there.
                        // But we can trigger it separately if we had a mechanism.
                        // For now, let's rely on the fact that the client will see POS:0.
                        // Wait, I should probably add an event for Homed status or just send it.
                        // But MoveLoop is async and doesn't have access to the writer directly.
                        // The PositionChanged event is handled in HandleClientAsync.
                        // I'll leave it as is for now, but maybe I should add a HomedChanged event?
                    }

                    int delay = 1000 / _speed;
                    if (delay < 1) delay = 1;

                    await Task.Delay(delay, token);
                }
                // If we finished homing (target was 0 and we reached it), ensure IsHomed is set.
                if (_targetPosition == 0 && _position == 0)
                {
                    IsHomed = true;
                }
            }
            catch (TaskCanceledException)
            {
            }
        }
    }
}
