using System.Windows.Controls;
using System.Windows.Markup;
using DataJackUIGui.ViewModels;

namespace DataJackUIGui.Views;

public partial class FaqView : UserControl, IComponentConnector
{
	public FaqView(FaqViewModel viewModel)
	{
		InitializeComponent();
		base.DataContext = viewModel;
	}
}
