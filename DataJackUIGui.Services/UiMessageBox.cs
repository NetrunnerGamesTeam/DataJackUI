using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Markdig.Wpf;
using Wpf.Ui.Controls;

namespace DataJackUIGui.Services;

public static class UiMessageBox
{
	private static MarkdownViewer CreateMarkdownControl(string md)
	{
		return new MarkdownViewer
		{
			Markdown = md,
			MaxWidth = 480.0,
			Margin = new Thickness(0.0, 2.0, 0.0, 4.0),
			CommandBindings = 
			{
				new CommandBinding(Commands.Hyperlink, delegate(object _, ExecutedRoutedEventArgs e)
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
				})
			}
		};
	}

	public static async Task<bool> ShowConfirmAsync(string title, string body, string confirmText = "OK", string cancelText = "Cancel")
	{
		return await ShowThreeOptionAsync(title, body, confirmText, "", cancelText) == Wpf.Ui.Controls.MessageBoxResult.Primary;
	}

	public static async Task<Wpf.Ui.Controls.MessageBoxResult> ShowThreeOptionAsync(string title, string body, string primaryText, string secondaryText = "", string cancelText = "Cancel")
	{
		Dispatcher? dispatcher = Application.Current?.Dispatcher;
		if (dispatcher != null && !dispatcher.CheckAccess())
		{
			return await dispatcher.InvokeAsync(() => ShowThreeOptionAsync(title, body, primaryText, secondaryText, cancelText)).Task.Unwrap();
		}
		bool hasSecondary = !string.IsNullOrWhiteSpace(secondaryText);
		bool hasCancel = !string.IsNullOrWhiteSpace(cancelText);
		object content;
		if (!string.IsNullOrWhiteSpace(body) && (body.Contains(":::spoiler") || body.Contains('[') || body.Contains("http") || body.Contains('\n') || body.Contains('#') || body.Contains('*') || body.Contains('•')))
		{
			StackPanel stack = new StackPanel
			{
				Orientation = Orientation.Vertical,
				MaxWidth = 480.0
			};
			string[] array = Regex.Split(body, "(:::spoiler[\\s\\S]*?:::)", RegexOptions.IgnoreCase);
			foreach (string part in array)
			{
				if (part.StartsWith(":::spoiler", StringComparison.OrdinalIgnoreCase))
				{
					Match m = Regex.Match(part, ":::spoiler\\s*([^\\r\\n]*)\\r?\\n([\\s\\S]*?):::", RegexOptions.IgnoreCase);
					string spoilerTitle = ((m.Success && !string.IsNullOrWhiteSpace(m.Groups[1].Value)) ? m.Groups[1].Value.Trim() : "Spoiler");
					string spoilerContent = (m.Success ? m.Groups[2].Value.Trim() : part);
					Expander expander = new Expander
					{
						Header = spoilerTitle,
						IsExpanded = false,
						Margin = new Thickness(0.0, 6.0, 0.0, 6.0),
						Foreground = Brushes.White,
						BorderBrush = new SolidColorBrush(Color.FromArgb(60, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
						BorderThickness = new Thickness(1.0),
						Padding = new Thickness(6.0),
						Content = CreateMarkdownControl(spoilerContent)
					};
					stack.Children.Add(expander);
				}
				else if (!string.IsNullOrWhiteSpace(part))
				{
					stack.Children.Add(CreateMarkdownControl(part.Trim()));
				}
			}
			content = new ScrollViewer
			{
				Content = stack,
				MaxHeight = 420.0,
				VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
				HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
			};
		}
		else
		{
			content = body;
		}
		Wpf.Ui.Controls.MessageBox msgBox = new Wpf.Ui.Controls.MessageBox
		{
			Title = title,
			Content = content,
			PrimaryButtonText = primaryText,
			SecondaryButtonText = (hasSecondary ? secondaryText : ""),
			CloseButtonText = (hasCancel ? cancelText : ""),
			IsCloseButtonEnabled = hasCancel
		};
		Window? mainWindow = Application.Current?.MainWindow;
		if (mainWindow != null && mainWindow.IsVisible)
		{
			msgBox.Owner = mainWindow;
		}
		return await msgBox.ShowDialogAsync();
	}
}
