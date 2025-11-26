using System;
using StageControl.Core.Enums;

namespace StageControl.Core.Interfaces
{
    public interface IStage
    {
        /// <summary>
        /// Moves the stage to the specified coordinates in millimeters.
        /// </summary>
        void MoveTo(double x, double y, double z);

        /// <summary>
        /// Homes all axes.
        /// </summary>
        void Home();

        /// <summary>
        /// Stops all axes immediately.
        /// </summary>
        void Stop();

        /// <summary>
        /// Gets the current position of the specified axis in millimeters.
        /// </summary>
        double GetPosition(Axis axis);

        /// <summary>
        /// Sets the speed of the specified axis in millimeters per second.
        /// </summary>
        void SetSpeed(Axis axis, double speedMmPerSec);

        /// <summary>
        /// Gets the speed of the specified axis in millimeters per second.
        /// </summary>
        double GetSpeed(Axis axis);

        /// <summary>
        /// Gets the limit (length) of the specified axis in millimeters.
        /// </summary>
        double GetAxisLimit(Axis axis);

        /// <summary>
        /// Event triggered when the position of any axis changes.
        /// </summary>
        event EventHandler PositionChanged;
    }
}
