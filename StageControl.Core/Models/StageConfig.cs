using System.Collections.Generic;

namespace StageControl.Core.Models
{
    public struct StageConfig
    {
        public Dictionary<string, StageAxisConfig> Axes { get; set; }
    }

    public struct StageAxisConfig
    {
        public double StepsPerMm { get; set; }
        public double LengthMm { get; set; }
        public double Speed { get; set; }
    }
}
