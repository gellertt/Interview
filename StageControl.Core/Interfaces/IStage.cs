using System;

namespace StageControl.Core.Interfaces
{
    public interface IStage
    {
        IMotor XAxis { get; }
        IMotor YAxis { get; }
        IMotor ZAxis { get; }

        /// <summary>
        /// Moves the stage to the specified coordinates in millimeters.
        /// </summary>
        void MoveTo(double x, double y, double z);

        /// <summary>
        /// Gets the current position in millimeters.
        /// </summary>
        (double X, double Y, double Z) GetPosition();
    }
}
