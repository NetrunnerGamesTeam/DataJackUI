using System.Windows.Markup;
using DataJackUIGui.ViewModels;
using Wpf.Ui.Controls;

namespace DataJackUIGui.Views;

public partial class LaunchOptionsDialog : FluentWindow, IComponentConnector
{
	private readonly LaunchOptionsViewModel _viewModel;

	public LaunchOptionsDialog(LaunchOptionsViewModel viewModel, long appId, string gameName)
	{
		LaunchOptionsDialog launchOptionsDialog = this;
		InitializeComponent();
		base.DataContext = (_viewModel = viewModel);
		_viewModel.CloseWith = delegate(bool ok)
		{
			if (launchOptionsDialog.IsLoaded)
			{
				launchOptionsDialog.DialogResult = ok;
				launchOptionsDialog.Close();
			}
		};
		base.Loaded += async delegate
		{
			await launchOptionsDialog._viewModel!.LoadAsync(appId, gameName);
		};
	}
}
