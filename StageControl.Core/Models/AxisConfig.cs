namespace StageControl.Core.Models
{
    public class AxisConfig
    {
        public double StepsPerMm { get; set; }
        public double LengthMm { get; set; }
        public double Speed { get; set; }
        public required string Ip { get; set; }
        public int Port { get; set; }
        public required MotorConfig Motor { get; set; }
    }
}
