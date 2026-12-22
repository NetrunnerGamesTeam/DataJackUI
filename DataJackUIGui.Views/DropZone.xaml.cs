using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;
using DataJackUIGui.ViewModels;
using Microsoft.Win32;

namespace DataJackUIGui.Views;

public partial class DropZone : UserControl, IComponentConnector
{
	private string? _dragLink;

	private DropInstallViewModel? Vm => base.DataContext as DropInstallViewModel;

	public DropZone()
	{
		InitializeComponent();
	}

	private void OnDragEnter(object sender, DragEventArgs e)
	{
		_dragLink = LinkTextFrom(e.Data);
		UpdateDrag(e, entering: true);
	}

	private void OnDragOver(object sender, DragEventArgs e)
	{
		UpdateDrag(e, entering: true);
	}

	private void OnDragLeave(object sender, DragEventArgs e)
	{
		_dragLink = null;
		if (Vm != null)
		{
			Vm.IsDragOver = false;
		}
	}

	private void UpdateDrag(DragEventArgs e, bool entering)
	{
		bool hasFiles = e.Data.GetDataPresent(DataFormats.FileDrop);
		bool hasLink = !hasFiles && SteamLinkParser.AppIdFrom(_dragLink).HasValue;
		e.Effects = ((hasFiles || hasLink) ? DragDropEffects.Copy : DragDropEffects.None);
		if (Vm != null)
		{
			Vm.IsDragOver = (hasFiles || hasLink) && entering;
		}
		e.Handled = true;
	}

	private async void OnDrop(object sender, DragEventArgs e)
	{
		if (Vm != null)
		{
			Vm.IsDragOver = false;
		}
		string? link = _dragLink;
		_dragLink = null;
		try
		{
			if (e.Data.GetDataPresent(DataFormats.FileDrop))
			{
				if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && Vm != null)
				{
					await Vm.HandleDropAsync(paths);
				}
			}
			else if (Vm != null)
			{
				await Vm.TryHandleLinkAsync(link ?? LinkTextFrom(e.Data));
			}
		}
		catch (Exception)
		{
		}
	}

	private static string? LinkTextFrom(IDataObject data)
	{
		string[] array = new string[2]
		{
			DataFormats.UnicodeText,
			DataFormats.Text
		};
		foreach (string format in array)
		{
			if (data.GetDataPresent(format) && data.GetData(format) is string { Length: >0 } s)
			{
				return s;
			}
		}
		(string, Encoding)[] array2 = new(string, Encoding)[2]
		{
			("UniformResourceLocatorW", Encoding.Unicode),
			("UniformResourceLocator", Encoding.Default)
		};
		for (int i = 0; i < array2.Length; i++)
		{
			var (format2, encoding) = array2[i];
			if (!data.GetDataPresent(format2))
			{
				continue;
			}
			object data2 = data.GetData(format2);
			if (!(data2 is string s2))
			{
				if (data2 is MemoryStream ms)
				{
					string decoded = encoding.GetString(ms.ToArray()).Split('\0')[0];
					if (decoded.Length > 0)
					{
						return decoded;
					}
				}
			}
			else if (s2.Length > 0)
			{
				return s2.Split('\0')[0];
			}
		}
		return null;
	}

	private async void OnBrowseClick(object sender, RoutedEventArgs e)
	{
		OpenFileDialog dialog = new OpenFileDialog
		{
			Title = Strings.Drop_Picker_Title,
			Multiselect = true,
			Filter = Strings.Drop_Picker_Filter
		};
		try
		{
			if (dialog.ShowDialog() == true && Vm != null)
			{
				await Vm.HandleDropAsync(dialog.FileNames);
			}
		}
		catch (Exception)
		{
		}
	}
}
