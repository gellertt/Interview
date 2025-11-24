using StageControl.Core.Interfaces;
using StageControl.Core.Models;

namespace StageControl.Core.Implementation
{
    public class Stage : IStage
    {
        private readonly CoordinateTransformer _transformer;

        public IMotor XAxis { get; }
        public IMotor YAxis { get; }
        public IMotor ZAxis { get; }

        public Stage(IMotor xAxis, IMotor yAxis, IMotor zAxis, CoordinateTransformer transformer)
        {
            XAxis = xAxis;
            YAxis = yAxis;
            ZAxis = zAxis;
            _transformer = transformer;
        }

        public void MoveTo(double x, double y, double z)
        {
            XAxis.MoveTo(_transformer.ToSteps(x));
            YAxis.MoveTo(_transformer.ToSteps(y));
            ZAxis.MoveTo(_transformer.ToSteps(z));
        }

        public (double X, double Y, double Z) GetPosition()
        {
            return (
                _transformer.ToMm(XAxis.Position),
                _transformer.ToMm(YAxis.Position),
                _transformer.ToMm(ZAxis.Position)
            );
        }
    }
}
