using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace StageControl.Wpf.Views
{
    public partial class MotorControl : UserControl
    {
        public static readonly DependencyProperty AxisNameProperty =
            DependencyProperty.Register("AxisName", typeof(string), typeof(MotorControl), new PropertyMetadata("Axis"));

        public string AxisName
        {
            get { return (string)GetValue(AxisNameProperty); }
            set { SetValue(AxisNameProperty, value); }
        }

        public static readonly DependencyProperty PositionProperty =
            DependencyProperty.Register("Position", typeof(double), typeof(MotorControl), new PropertyMetadata(0.0));

        public double Position
        {
            get { return (double)GetValue(PositionProperty); }
            set { SetValue(PositionProperty, value); }
        }

        public static readonly DependencyProperty SpeedProperty =
            DependencyProperty.Register("Speed", typeof(int), typeof(MotorControl), new PropertyMetadata(1000));

        public int Speed
        {
            get { return (int)GetValue(SpeedProperty); }
            set { SetValue(SpeedProperty, value); }
        }

        public static readonly DependencyProperty StepSizeProperty =
            DependencyProperty.Register("StepSize", typeof(double), typeof(MotorControl), new PropertyMetadata(10.0));

        public double StepSize
        {
            get { return (double)GetValue(StepSizeProperty); }
            set { SetValue(StepSizeProperty, value); }
        }

        public static readonly DependencyProperty TargetPositionProperty =
            DependencyProperty.Register("TargetPosition", typeof(double), typeof(MotorControl), new PropertyMetadata(0.0));

        public double TargetPosition
        {
            get { return (double)GetValue(TargetPositionProperty); }
            set { SetValue(TargetPositionProperty, value); }
        }

        public static readonly DependencyProperty MoveRelativeCommandProperty =
            DependencyProperty.Register("MoveRelativeCommand", typeof(ICommand), typeof(MotorControl), new PropertyMetadata(null));

        public ICommand MoveRelativeCommand
        {
            get { return (ICommand)GetValue(MoveRelativeCommandProperty); }
            set { SetValue(MoveRelativeCommandProperty, value); }
        }

        public static readonly DependencyProperty MoveAbsoluteCommandProperty =
            DependencyProperty.Register("MoveAbsoluteCommand", typeof(ICommand), typeof(MotorControl), new PropertyMetadata(null));

        public ICommand MoveAbsoluteCommand
        {
            get { return (ICommand)GetValue(MoveAbsoluteCommandProperty); }
            set { SetValue(MoveAbsoluteCommandProperty, value); }
        }

        public static readonly DependencyProperty AxisIdProperty =
            DependencyProperty.Register("AxisId", typeof(string), typeof(MotorControl), new PropertyMetadata(""));

        public string AxisId
        {
            get { return (string)GetValue(AxisIdProperty); }
            set { SetValue(AxisIdProperty, value); }
        }

        public MotorControl()
        {
            InitializeComponent();
            // Set DataContext to this for internal bindings
            if (this.Content is FrameworkElement content)
            {
                content.DataContext = this;
            }
        }

        private void OnNegativeMove(object sender, RoutedEventArgs e)
        {
            MoveRelativeCommand?.Execute($"{AxisId}:-");
        }

        private void OnPositiveMove(object sender, RoutedEventArgs e)
        {
            MoveRelativeCommand?.Execute($"{AxisId}:+");
        }

        private void OnAbsoluteMove(object sender, RoutedEventArgs e)
        {
            MoveAbsoluteCommand?.Execute(AxisId);
        }
    }
}
