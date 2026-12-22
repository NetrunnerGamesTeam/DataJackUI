using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using DataJackUIGui.ViewModels;

namespace DataJackUIGui.Views;

public partial class HomeView : UserControl, IComponentConnector
{
	private readonly HomeViewModel _viewModel;

	private HwndSource? _hwndSource;

	private const int WM_MOUSEHWHEEL = 526;

	private DateTime _lastTouchpadScrollTime = DateTime.MinValue;

	public HomeView(HomeViewModel viewModel)
	{
		InitializeComponent();
		base.DataContext = (_viewModel = viewModel);
		base.Loaded += OnLoaded;
		base.Unloaded += OnUnloaded;
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		_ = _viewModel.LoadAsync();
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
			ScrollViewer recentScroller = RecentScroller;
			if (recentScroller != null && recentScroller.IsMouseOver)
			{
				RecentScroller.ScrollToHorizontalOffset(RecentScroller.HorizontalOffset + (double)delta);
				handled = true;
			}
		}
		return IntPtr.Zero;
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

	private void RecentStrip_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
	{
		if (!(sender is ScrollViewer sv))
		{
			return;
		}
		if (IsTouchpadVerticalGesture(e.Delta))
		{
			if (Root != null)
			{
				Root.ScrollToVerticalOffset(Root.VerticalOffset - (double)e.Delta);
				e.Handled = true;
			}
		}
		else
		{
			sv.ScrollToHorizontalOffset(sv.HorizontalOffset - (double)e.Delta);
			e.Handled = true;
		}
	}
}
