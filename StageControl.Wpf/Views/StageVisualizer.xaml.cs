using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StageControl.Wpf.ViewModels;

namespace StageControl.Wpf.Views
{
    public partial class StageVisualizer : UserControl
    {
        public StageVisualizer()
        {
            InitializeComponent();
        }

        private void StageCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                var position = e.GetPosition(StageCanvas);
                // Center the stage on the click
                double x = position.X - (StageRect.Width / 2);
                double y = position.Y - (StageRect.Height / 2);

                // Ensure within bounds (optional, but good practice)
                // For now, just passing the raw click or adjusted click

                if (viewModel.MoveToCommand.CanExecute(new Point(x, y)))
                {
                    viewModel.MoveToCommand.Execute(new Point(x, y));
                }
            }
        }
    }
}
