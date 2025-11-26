using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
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

        private object _sendLock = new object();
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
            if (config == null) throw new ArgumentNullException(nameof(config));

            _ip = config.Ip;
            _port = config.Port;
            _speed = config.Speed;

            Connect();
        }

        private void Connect()
        {
            try
            {
                _client = new TcpClient();
                // Use a short timeout for connection to avoid hanging UI if server is not up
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

                // Explicitly request initial position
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
                // In a real app we might want to retry or expose connection status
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
                        // Check if this is a command response (OK or ERROR) or a status update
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
                                // Received response but no one waiting? Log it.
                                Console.WriteLine($"[TcpMotor] Unhandled Response: {line}");
                            }
                        }
                        else
                        {
                            // It's a status update (COMPLETED, STOPPED, INTERRUPTED)
                            Console.WriteLine($"[TcpMotor] Status: {line.Substring(7)}");
                            if (line.EndsWith("COMPLETED") && line.Contains("-HOME:"))
                            {
                                _isHomed = true;
                            }
                        }
                    }
                    else
                    {
                        // Fallback for any other messages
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

                    // Wait for response (with timeout)
                    if (tcs.Task.Wait(2000))
                    {
                        string response = tcs.Task.Result;
                        // Check for new success format: STATUS:{id}-{cmd}:OK
                        if (response.EndsWith(":OK"))
                        {
                            return response;
                        }
                        // Check for error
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
            _targetPosition = position; // Optimistic update
            string response = SendCommandWithResponse($"MOVE:{position}");
            // Response validation handled in SendCommandWithResponse or here if specific checks needed
        }

        public void Home()
        {
            string response = SendCommandWithResponse("HOME");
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
