using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using DataJackUIGui.ViewModels;

namespace DataJackUIGui.Views;

public partial class DownloadView : UserControl, IComponentConnector
{
	private readonly DownloadViewModel _viewModel;

	private HwndSource? _hwndSource;

	private const int WM_MOUSEHWHEEL = 526;

	private DateTime _lastTouchpadScrollTime = DateTime.MinValue;

	public DownloadView(DownloadViewModel viewModel)
	{
		InitializeComponent();
		base.DataContext = (_viewModel = viewModel);
		_ = viewModel.LoadBrowseSectionsAsync();
		base.Loaded += OnLoaded;
		base.Unloaded += OnUnloaded;
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		_viewModel.SyncFastFetch();
		if (_hwndSource == null)
		{
			Window window = Window.GetWindow(this);
			if (window != null)
			{
				_hwndSource = PresentationSource.FromVisual(window) as HwndSource;
				_hwndSource?.AddHook(WndProc);
			}
		}
	}

	private void OnUnloaded(object sender, RoutedEventArgs e)
	{
		_hwndSource?.RemoveHook(WndProc);
		_hwndSource = null;
	}

	private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
	{
		if (msg == 526)
		{
			short delta = (short)((long)wParam >> 16);
			ScrollViewer? scroller = GetActiveStripScroller();
			if (scroller != null)
			{
				scroller.ScrollToHorizontalOffset(scroller.HorizontalOffset + (double)delta);
				handled = true;
			}
		}
		return IntPtr.Zero;
	}

	private ScrollViewer? GetActiveStripScroller()
	{
		ScrollViewer weeklyTopSellersScroller = WeeklyTopSellersScroller;
		if (weeklyTopSellersScroller != null && weeklyTopSellersScroller.IsMouseOver)
		{
			return WeeklyTopSellersScroller;
		}
		ScrollViewer latestMonthHitsScroller = LatestMonthHitsScroller;
		if (latestMonthHitsScroller != null && latestMonthHitsScroller.IsMouseOver)
		{
			return LatestMonthHitsScroller;
		}
		return null;
	}

	private bool IsTouchpadVerticalGesture(int delta)
	{
		DateTime now = DateTime.UtcNow;
		if (Math.Abs(delta) < 120 || Math.Abs(delta) % 120 != 0)
		{
			_lastTouchpadScrollTime = now;
			return true;
		}
		if ((now - _lastTouchpadScrollTime).TotalMilliseconds < 500.0)
		{
			_lastTouchpadScrollTime = now;
			return true;
		}
		return false;
	}

	private void FeaturedStrip_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
	{
		if (!(sender is ScrollViewer sv))
		{
			return;
		}
		if (IsTouchpadVerticalGesture(e.Delta))
		{
			if (MainScrollViewer != null)
			{
				MainScrollViewer.ScrollToVerticalOffset(MainScrollViewer.VerticalOffset - (double)e.Delta);
				e.Handled = true;
			}
		}
		else
		{
			sv.ScrollToHorizontalOffset(sv.HorizontalOffset - (double)e.Delta);
			e.Handled = true;
		}
	}

	private void CardScroller_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
	{
		if (!e.Handled && MainScrollViewer != null)
		{
			MainScrollViewer.ScrollToVerticalOffset(MainScrollViewer.VerticalOffset - (double)e.Delta * 0.8);
			e.Handled = true;
		}
	}
}
