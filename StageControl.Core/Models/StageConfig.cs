namespace StageControl.Core.Models
{
    public struct StageConfig
    {
        public Dictionary<string, StageAxisConfig> Axes { get; set; }
    }
}
