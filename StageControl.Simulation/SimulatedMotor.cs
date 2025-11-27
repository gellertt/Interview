namespace StageControl.Simulation
{
    public class SimulatedMotor : IDisposable
    {
        private readonly MotorPhysics _physics;
        private readonly MotorServer _server;
        private long _nextCommandId = 1;

        public int Position => _physics.Position;
        public int TargetPosition => _physics.TargetPosition;
        public bool IsHomed => _physics.IsHomed;

        public int Speed
        {
            get => _physics.Speed;
            set => _physics.Speed = value;
        }

        public SimulatedMotor(string axisName, int initialPosition)
        {
            _physics = new MotorPhysics(axisName, initialPosition);
            _server = new MotorServer();

            _physics.PositionChanged += (s, p) => _server.BroadcastPosition(p);
            _physics.StatusMessage += (s, msg) => _server.BroadcastStatus(msg);
        }

        public void Start(string ip, int port)
        {
            _physics.Start();
            _server.Start(ip, port, ProcessCommand);
        }

        public void StopServer()
        {
            _server.Stop();
            _physics.StopPhysics();
        }

        public void Dispose()
        {
            _server.Dispose();
            _physics.Dispose();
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

                    _physics.MoveTo(pos, cmdId);
                    return $"STATUS:{cmdId}-MOVE:OK";
                }
                else if (command == "HOME")
                {
                    _physics.Home(cmdId);
                    return $"STATUS:{cmdId}-HOME:OK";
                }
                else if (command == "STOP")
                {
                    _physics.Stop(cmdId);
                    return $"STATUS:{cmdId}-STOP:OK";
                }
                else if (command == "GETPOS")
                {
                    _server.BroadcastPosition(_physics.Position);
                    return $"STATUS:{cmdId}-GETPOS:OK";
                }
                else if (command.StartsWith("SET_SPEED:"))
                {
                    if (!int.TryParse(command.Substring(10), out int speed))
                        return $"STATUS:{cmdId}-SET_SPEED:ERROR:Invalid speed format";

                    _physics.Speed = speed;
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
    }
}
