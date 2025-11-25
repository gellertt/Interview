namespace StageControl.Core.Models
{
    public class TcpMotorConfig
    {
        public string Ip { get; set; } = "127.0.0.1";
        public int Port { get; set; }
        public int Speed { get; set; } = 1000;
    }
}
