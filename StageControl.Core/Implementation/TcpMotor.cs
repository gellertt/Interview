using System.Net.Sockets;
using System.Text;
using StageControl.Core.Interfaces;
using StageControl.Core.Models;

namespace StageControl.Core.Implementation
{
    public class TcpMotor : IMotor, IDisposable
    {
        private readonly string _ip;
        private readonly int _port;

        private TcpClient? _client;
        private StreamReader? _reader;
        private StreamWriter? _writer;
        private CancellationTokenSource? _cts;
        private int _position;
        private int _targetPosition;
        private bool _isHomed;
        private int _speed;

        private object _sendLock = new();
        private volatile TaskCompletionSource<string>? _pendingResponse;

        public event EventHandler<int>? PositionChanged;

        public int Position => _position;
        public int TargetPosition => _targetPosition;
        public bool IsHomed => _isHomed;

        public int Speed
        {
            get => _speed;
            set
            {
                _speed = value;
                try
                {
                    SendCommandWithResponse($"SET_SPEED:{value}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to set speed: {ex.Message}");
                }
            }
        }

        public TcpMotor(TcpMotorConfig config)
        {
            ArgumentNullException.ThrowIfNull(config);

            _ip = config.Ip;
            _port = config.Port;

            Connect();
        }

        private void Connect()
        {
            try
            {
                _client = new TcpClient();

                var result = _client.BeginConnect(_ip, _port, null, null);
                var success = result.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(1));
                if (!success)
                {
                    throw new TimeoutException($"Failed to connect to motor at {_ip}:{_port}");
                }
                _client.EndConnect(result);

                var stream = _client.GetStream();
                _reader = new StreamReader(stream, Encoding.UTF8);
                _writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

                _cts = new CancellationTokenSource();
                Task.Factory.StartNew(() => ListenLoop(_cts.Token), _cts.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);

                try
                {
                    SendCommandWithResponse("GETPOS");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to get initial position: {ex.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Connection error: {ex.Message}");
            }
        }

        private async Task ListenLoop(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested && _client != null && _client.Connected)
                {
                    if (_reader == null) break;
                    var line = await _reader.ReadLineAsync();
                    if (line == null) break;

                    if (line.StartsWith("POS:"))
                    {
                        if (int.TryParse(line.Substring(4), out int pos))
                        {
                            _position = pos;
                            PositionChanged?.Invoke(this, _position);
                        }
                    }
                    else if (line.StartsWith("HOMED:"))
                    {
                        if (bool.TryParse(line.Substring(6), out bool homed))
                        {
                            _isHomed = homed;
                        }
                    }
                    else if (line.StartsWith("STATUS:"))
                    {
                        if (line.EndsWith(":OK") || line.Contains(":ERROR:"))
                        {
                            var tcs = _pendingResponse;
                            if (tcs != null)
                            {
                                Console.WriteLine($"[TcpMotor] Response: {line}");
                                tcs.TrySetResult(line);
                            }
                            else
                            {
                                Console.WriteLine($"[TcpMotor] Unhandled Response: {line}");
                            }
                        }
                        else
                        {
                            Console.WriteLine($"[TcpMotor] Status: {line.Substring(7)}");
                            if (line.EndsWith("COMPLETED") && line.Contains("-HOME:"))
                            {
                                _isHomed = true;
                            }
                        }
                    }
                    else
                    {
                        var tcs = _pendingResponse;
                        if (tcs != null)
                        {
                            tcs.TrySetResult(line);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Listen error: {ex.Message}");
            }
        }

        private string SendCommandWithResponse(string command)
        {
            if (_client == null || !_client.Connected) throw new InvalidOperationException("Not connected");

            var tcs = new TaskCompletionSource<string>();

            lock (_sendLock)
            {
                _pendingResponse = tcs;
                try
                {
                    if (_writer != null)
                    {
                        _writer.WriteLine(command);
                    }
                    else
                    {
                        throw new InvalidOperationException("Writer is null");
                    }

                    if (tcs.Task.Wait(2000))
                    {
                        string response = tcs.Task.Result;
                        if (response.EndsWith(":OK"))
                        {
                            return response;
                        }
                        if (response.Contains(":ERROR:"))
                        {
                            throw new InvalidOperationException(response);
                        }
                        return response;
                    }
                    else
                    {
                        throw new TimeoutException("Command timed out");
                    }
                }
                finally
                {
                    _pendingResponse = null;
                }
            }
        }

        public void MoveTo(int position)
        {
            _targetPosition = position;
            SendCommandWithResponse($"MOVE:{position}");
        }

        public void Home()
        {
            SendCommandWithResponse("HOME");
        }

        public void Stop()
        {
            try
            {
                SendCommandWithResponse("STOP");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Stop failed: {ex.Message}");
            }
        }

        public void Dispose()
        {
            _cts?.Cancel();
            _client?.Close();
        }
    }
}
