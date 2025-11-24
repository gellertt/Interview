using System.Windows;
using System.Windows.Controls;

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

        public MotorControl()
        {
            InitializeComponent();
            // Set DataContext to this for internal bindings, but this breaks external binding if not careful.
            // Better to use RelativeSource in XAML or set LayoutRoot DataContext.
            // Actually, for UserControl with DependencyProperties, usually we bind inside the control to the control's properties.
            (this.Content as FrameworkElement).DataContext = this;
        }
    }
}
