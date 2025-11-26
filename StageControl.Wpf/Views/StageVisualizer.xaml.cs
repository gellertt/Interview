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

        private void StageCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.ViewWidth = e.NewSize.Width;
                viewModel.ViewHeight = e.NewSize.Height;
            }
        }

        private void Stage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                // Get position relative to the Canvas (which represents the View)
                var position = e.GetPosition(StageCanvas);

                if (viewModel.MoveToCommand.CanExecute(position))
                {
                    viewModel.MoveToCommand.Execute(position);
                }
            }
        }
    }
}
