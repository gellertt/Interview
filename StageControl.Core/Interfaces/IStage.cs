using System;

namespace StageControl.Core.Interfaces
{
    public interface IStage
    {
        /// <summary>
        /// Sets the speed of the specified axis.
        /// </summary>
        void SetSpeed(string axis, int speed);

        /// <summary>
        /// Gets the speed of the specified axis.
        /// </summary>
        int GetSpeed(string axis);

        /// <summary>
        /// Moves the stage to the specified coordinates in millimeters.
        /// </summary>
        void MoveTo(double x, double y, double z);

        /// <summary>
        /// Gets the current position in millimeters.
        /// </summary>
        (double X, double Y, double Z) GetPosition();

        /// <summary>
        /// Moves all axes to the home position.
        /// </summary>
        void Home();

        /// <summary>
        /// Event triggered when any axis position changes.
        /// </summary>
        event EventHandler PositionChanged;
    }
}
