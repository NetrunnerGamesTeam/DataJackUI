using System.Windows.Controls;
using System.Windows.Markup;
using DataJackUIGui.ViewModels;

namespace DataJackUIGui.Views;

public partial class CloudSavesView : UserControl, IComponentConnector
{
	public CloudSavesView(CloudSavesViewModel viewModel)
	{
		InitializeComponent();
		base.DataContext = viewModel;
		base.Loaded += async delegate
		{
			await viewModel.InitializeAsync();
		};
	}
}
