using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DataJackUIGui.ViewModels;

namespace DataJackUIGui.Views;

public partial class ManageView : UserControl, IComponentConnector, IStyleConnector
{
	private readonly ManageViewModel _viewModel;

	public ManageView(ManageViewModel viewModel)
	{
		InitializeComponent();
		base.DataContext = (_viewModel = viewModel);
		_viewModel.ScrollToTop = ScrollGridToTop;
		base.Loaded += async delegate
		{
			await _viewModel.LoadAsync();
		};
	}

	private void ScrollGridToTop()
	{
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			FindDescendant<ScrollViewer>(TileScroller)?.ScrollToTop();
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

	private void Tile_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
	{
		if (e.NewValue is LuaTileViewModel tile)
		{
			_viewModel.ResolveTile(tile);
		}
	}

	private void Tile_Loaded(object sender, RoutedEventArgs e)
	{
		if (sender is FrameworkElement { DataContext: LuaTileViewModel tile })
		{
			_viewModel.ResolveTile(tile);
		}
	}

	private void Tile_Click(object sender, MouseButtonEventArgs e)
	{
		if ((!(e.OriginalSource is DependencyObject src) || FindAncestor<ButtonBase>(src) == null) && sender is FrameworkElement { DataContext: LuaTileViewModel tile })
		{
			if (_viewModel.IsSelecting)
			{
				tile.IsSelected = !tile.IsSelected;
			}
			else
			{
				_viewModel.OpenDetailCommand.Execute(tile);
			}
		}
	}

	private void ToggleSelect_Click(object sender, RoutedEventArgs e)
	{
		if (sender is FrameworkElement { DataContext: LuaTileViewModel tile })
		{
			tile.IsSelected = !tile.IsSelected;
		}
	}

	private void Scrim_Click(object sender, MouseButtonEventArgs e)
	{
		_viewModel.CloseDetailCommand.Execute(null);
	}

	private void ViewTab_Click(object sender, RoutedEventArgs e)
	{
		CubicEase ease = new CubicEase
		{
			EasingMode = EasingMode.EaseOut
		};
		TranslateTransform tt = (TileScroller.RenderTransform as TranslateTransform) ?? new TranslateTransform();
		TileScroller.RenderTransform = tt;
		TileScroller.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(180.0))
		{
			EasingFunction = ease
		});
		tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10.0, 0.0, TimeSpan.FromMilliseconds(180.0))
		{
			EasingFunction = ease
		});
	}

	private static T? FindAncestor<T>(DependencyObject current) where T : DependencyObject
	{
		while (current != null)
		{
			if (current is T match)
			{
				return match;
			}
			current = VisualTreeHelper.GetParent(current);
		}
		return null;
	}
}
