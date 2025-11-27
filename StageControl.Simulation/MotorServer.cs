using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace StageControl.Simulation
{
    public class MotorServer : IDisposable
    {
        private TcpListener? _listener;
        private CancellationTokenSource? _serverCts;
        private readonly ConcurrentDictionary<Guid, ClientContext> _clients = new();

        private Func<string, string>? _commandHandler;

        public void Start(string ip, int port, Func<string, string> commandHandler)
        {
            Stop();

            _commandHandler = commandHandler;
            _serverCts = new CancellationTokenSource();

            IPAddress ipAddress = IPAddress.Parse(ip);
            _listener = new TcpListener(ipAddress, port);
            _listener.Start();

            Task.Factory.StartNew(() => AcceptClientsAsync(_serverCts.Token),
                _serverCts.Token,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }

        public void Stop()
        {
            _serverCts?.Cancel();
            _listener?.Stop();

            foreach (var client in _clients.Values)
            {
                client.Dispose();
            }
            _clients.Clear();
        }

        public void Dispose()
        {
            Stop();
            _serverCts?.Dispose();
        }

        public void BroadcastPosition(int position)
        {
            Broadcast($"POS:{position}");
        }

        public void BroadcastStatus(string message)
        {
            Broadcast($"STATUS:{message}");
        }

        private void Broadcast(string message)
        {
            foreach (var clientContext in _clients.Values)
            {
                _ = clientContext.WriteAsync(message);
            }
        }

        private async Task AcceptClientsAsync(CancellationToken token)
        {
            if (_listener == null) return;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var client = await _listener.AcceptTcpClientAsync();
                    var clientId = Guid.NewGuid();
                    var context = new ClientContext(client);
                    _clients.TryAdd(clientId, context);

                    _ = Task.Run(() => HandleClientAsync(clientId, context, token));
                }
            }
            catch (ObjectDisposedException) { }
            catch (Exception ex)
            {
                Console.WriteLine($"Server error: {ex.Message}");
            }
        }

        private async Task HandleClientAsync(Guid clientId, ClientContext context, CancellationToken token)
        {
            try
            {
                using (context)
                {
                    while (!token.IsCancellationRequested && context.IsConnected)
                    {
                        var line = await context.Reader.ReadLineAsync();
                        if (line == null) break;

                        if (_commandHandler != null)
                        {
                            string response = _commandHandler(line);
                            await context.WriteAsync(response);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Client error: {ex.Message}");
            }
            finally
            {
                _clients.TryRemove(clientId, out _);
            }
        }

        private class ClientContext : IDisposable
        {
            public TcpClient Client { get; }
            public StreamReader Reader { get; }
            private readonly StreamWriter _writer;
            private readonly SemaphoreSlim _writeLock = new SemaphoreSlim(1, 1);

            public bool IsConnected => Client.Connected;

            public ClientContext(TcpClient client)
            {
                Client = client;
                var stream = client.GetStream();
                Reader = new StreamReader(stream, Encoding.UTF8);
                _writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
            }

            public async Task WriteAsync(string message)
            {
                await _writeLock.WaitAsync();
                try
                {
                    await _writer.WriteLineAsync(message);
                }
                catch
                {
                    // Ignore write errors (client disconnected)
                }
                finally
                {
                    _writeLock.Release();
                }
            }

            public void Dispose()
            {
                _writeLock.Dispose();
                Reader.Dispose();
                _writer.Dispose();
                Client.Dispose();
            }
        }
    }
}
