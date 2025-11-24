namespace StageControl.Core.Models
{
    public class CoordinateTransformer
    {
        private readonly double _stepsPerMm;

        public CoordinateTransformer(double stepsPerMm)
        {
            _stepsPerMm = stepsPerMm;
        }

        public int ToSteps(double mm)
        {
            return (int)(mm * _stepsPerMm);
        }

        public double ToMm(int steps)
        {
            return steps / _stepsPerMm;
        }
    }
}
