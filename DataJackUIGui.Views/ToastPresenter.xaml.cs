using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Models;

namespace DataJackUIGui.Views;

public partial class ToastPresenter : UserControl, IComponentConnector, IStyleConnector
{
	public ObservableCollection<ToastItem> Toasts { get; } = new ObservableCollection<ToastItem>();

	public ToastPresenter()
	{
		InitializeComponent();
	}

	public void AddToast(string title, string message, bool error, string? actionLabel = null, Action? onAction = null)
	{
		ToastItem item = new ToastItem
		{
			Title = title,
			Message = message,
			IsError = error,
			ActionLabel = actionLabel,
			OnAction = onAction
		};
		item.DismissCommand = new RelayCommand(delegate
		{
			Dismiss(item);
		});
		item.ActionCommand = new RelayCommand(delegate
		{
			Dismiss(item);
			onAction?.Invoke();
		});
		while (Toasts.Count >= 4)
		{
			Toasts[0].Timer?.Stop();
			Toasts.RemoveAt(0);
		}
		Toasts.Add(item);
		if (!item.HasAction)
		{
			DispatcherTimer timer = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(3.5)
			};
			timer.Tick += delegate
			{
				timer.Stop();
				Dismiss(item);
			};
			item.Timer = timer;
			timer.Start();
		}
	}

	public void Dismiss(ToastItem item)
	{
		item.Timer?.Stop();
		Toasts.Remove(item);
	}

	private void OnToastMouseEnter(object sender, MouseEventArgs e)
	{
		if ((sender as FrameworkElement)?.DataContext is ToastItem { Timer: not null } item)
		{
			item.Timer.Stop();
		}
	}

	private void OnToastMouseLeave(object sender, MouseEventArgs e)
	{
		if ((sender as FrameworkElement)?.DataContext is ToastItem { Timer: not null, HasAction: false } item)
		{
			item.Timer.Interval = TimeSpan.FromSeconds(2.0);
			item.Timer.Start();
		}
	}
}
