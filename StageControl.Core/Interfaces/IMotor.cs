using System;

namespace StageControl.Core.Interfaces
{
    public interface IMotor
    {
        /// <summary>
        /// Current position in steps.
        /// </summary>
        int Position { get; }

        /// <summary>
        /// Target position in steps.
        /// </summary>
        int TargetPosition { get; }

        /// <summary>
        /// Indicates if the motor has been homed.
        /// </summary>
        bool IsHomed { get; }

        /// <summary>
        /// Speed in steps per second.
        /// </summary>
        int Speed { get; set; }

        /// <summary>
        /// Event triggered when position changes.
        /// </summary>
        event EventHandler<int> PositionChanged;

        /// <summary>
        /// Moves the motor to the specified position.
        /// </summary>
        /// <param name="position">Target position in steps.</param>
        void MoveTo(int position);

        /// <summary>
        /// Moves the motor to the home position (0).
        /// </summary>
        void Home();

        /// <summary>
        /// Stops the motor immediately.
        /// </summary>
        void Stop();
    }
}
