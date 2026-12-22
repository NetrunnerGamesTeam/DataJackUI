using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using DataJackUIGui.ViewModels;

namespace DataJackUIGui.Views;

public partial class OnlineFixesView : UserControl, IComponentConnector
{
	private readonly OnlineFixesViewModel _vm;

	public OnlineFixesView(OnlineFixesViewModel viewModel)
	{
		InitializeComponent();
		base.DataContext = (_vm = viewModel);
		_vm.ScrollToTop = delegate
		{
			ViewUiHelper.ScrollToTop(base.Dispatcher, GameScroller);
		};
		base.Loaded += async delegate
		{
			await _vm.LoadAsync();
		};
		ViewUiHelper.WireHyperlinkCommands(this);
	}

	private void Markdown_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
	{
		ViewUiHelper.ForwardMouseWheel(sender, e);
	}

	private void Scrim_Click(object sender, MouseButtonEventArgs e)
	{
		ViewUiHelper.DismissDetailFlyout(_vm.CloseDetailCommand);
	}

	private void Close_Click(object sender, RoutedEventArgs e)
	{
		ViewUiHelper.DismissDetailFlyout(_vm.CloseDetailCommand);
	}
}
