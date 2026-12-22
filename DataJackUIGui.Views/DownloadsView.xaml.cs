using System.Windows.Controls;
using System.Windows.Markup;
using DataJackUIGui.ViewModels;

namespace DataJackUIGui.Views;

public partial class DownloadsView : UserControl, IComponentConnector
{
	public DownloadsView(DownloadsViewModel viewModel)
	{
		InitializeComponent();
		base.DataContext = viewModel;
	}
}
