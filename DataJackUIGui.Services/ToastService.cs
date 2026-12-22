using System;
using System.Windows;
using System.Windows.Threading;
using DataJackUIGui.Views;

namespace DataJackUIGui.Services;

public class ToastService
{
	private ToastPresenter? _presenter;

	public void Attach(ToastPresenter presenter)
	{
		_presenter = presenter;
	}

	public void Show(string title, string message, bool error = false)
	{
		Dispatcher? dispatcher = Application.Current?.Dispatcher;
		if (dispatcher != null)
		{
			if (dispatcher.CheckAccess())
			{
				Post();
			}
			else
			{
				dispatcher.Invoke(Post);
			}
		}
		void Post()
		{
			_presenter?.AddToast(title, message, error);
		}
	}

	public void ShowAction(string title, string message, string actionLabel, Action onAction, bool error = false)
	{
		Dispatcher? dispatcher = Application.Current?.Dispatcher;
		if (dispatcher != null)
		{
			if (dispatcher.CheckAccess())
			{
				Post();
			}
			else
			{
				dispatcher.Invoke(Post);
			}
		}
		void Post()
		{
			_presenter?.AddToast(title, message, error, actionLabel, onAction);
		}
	}
}
