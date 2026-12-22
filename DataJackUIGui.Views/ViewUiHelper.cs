using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Threading;
using DataJackUIGui.Services;
using Markdig.Wpf;

namespace DataJackUIGui.Views;

public static class ViewUiHelper
{
	public static void WireHyperlinkCommands(UserControl control)
	{
		control.CommandBindings.Add(new CommandBinding(Commands.Hyperlink, delegate(object _, ExecutedRoutedEventArgs e)
		{
			if (e.Parameter is string text && !string.IsNullOrWhiteSpace(text))
			{
				try
				{
					SteamService.OpenUrl(text);
				}
				catch
				{
				}
			}
			e.Handled = true;
		}));
		control.AddHandler(Hyperlink.RequestNavigateEvent, (RequestNavigateEventHandler)delegate(object _, RequestNavigateEventArgs e)
		{
			e.Handled = true;
		});
	}

	public static void ForwardMouseWheel(object sender, MouseWheelEventArgs e)
	{
		if (!e.Handled && sender is UIElement el)
		{
			e.Handled = true;
			el.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
			{
				RoutedEvent = UIElement.MouseWheelEvent,
				Source = sender
			});
		}
	}

	public static void ScrollToTop(Dispatcher dispatcher, DependencyObject container)
	{
		dispatcher.BeginInvoke((Action)delegate
		{
			FindDescendant<ScrollViewer>(container)?.ScrollToTop();
		}, DispatcherPriority.Background);
	}

	public static void DismissDetailFlyout(ICommand? closeCommand)
	{
		Mouse.Capture(null);
		Mouse.OverrideCursor = null;
		closeCommand?.Execute(null);
	}

	public static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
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
}
