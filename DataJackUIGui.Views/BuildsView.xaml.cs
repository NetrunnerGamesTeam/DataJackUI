using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DataJackUIGui.ViewModels;

namespace DataJackUIGui.Views;

public partial class BuildsView : UserControl, IComponentConnector, IStyleConnector
{
	private readonly BuildsViewModel _viewModel;

	public BuildsView(BuildsViewModel viewModel)
	{
		InitializeComponent();
		base.DataContext = (_viewModel = viewModel);
		_viewModel.ScrollToTop = ScrollListToTop;
		base.Loaded += async delegate
		{
			await _viewModel.LoadAsync();
		};
	}

	private void ScrollListToTop()
	{
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			FindDescendant<ScrollViewer>(GameList)?.ScrollToTop();
		}, DispatcherPriority.Background);
	}

	private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
	{
		int count = VisualTreeHelper.GetChildrenCount(root);
		for (int i = 0; i < count; i++)
		{
			DependencyObject child = VisualTreeHelper.GetChild(root, i);
			if (child is T match)
			{
				return match;
			}
			T? found = FindDescendant<T>(child);
			if (found != null)
			{
				return found;
			}
		}
		return null;
	}

	private void GameRow_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
	{
		if (e.NewValue is LuaTileViewModel game)
		{
			_viewModel.ResolveGame(game);
		}
	}

	private void GameRow_Loaded(object sender, RoutedEventArgs e)
	{
		if (sender is FrameworkElement { DataContext: LuaTileViewModel game })
		{
			_viewModel.ResolveGame(game);
		}
	}

	private void BuildsTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (e.OriginalSource == BuildsTabControl && BuildsTabControl.SelectedContent is UIElement content)
		{
			CubicEase ease = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			};
			TranslateTransform tt = (TranslateTransform)(content.RenderTransform = (content.RenderTransform as TranslateTransform) ?? new TranslateTransform());
			content.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(180.0))
			{
				EasingFunction = ease
			});
			tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10.0, 0.0, TimeSpan.FromMilliseconds(180.0))
			{
				EasingFunction = ease
			});
		}
	}
}
