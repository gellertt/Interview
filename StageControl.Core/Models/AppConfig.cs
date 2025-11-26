using System.Collections.Generic;

namespace StageControl.Core.Models
{
    public class AppConfig
    {
        public Dictionary<string, AxisConfig> Axes { get; set; }
    }

    public class AxisConfig
    {
        public double StepsPerMm { get; set; }
        public double LengthMm { get; set; }
        public double Speed { get; set; }
        public string Ip { get; set; }
        public int Port { get; set; }
        public MotorConfig Motor { get; set; }
    }

    public class MotorConfig
    {

        public int InitialPosition { get; set; }
    }
}
