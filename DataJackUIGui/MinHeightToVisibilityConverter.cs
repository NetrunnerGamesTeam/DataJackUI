using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace DataJackUIGui;

public class MinHeightToVisibilityConverter : IMultiValueConverter
{
	public object Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture)
	{
		int num;
		if (values.Length != 0)
		{
			object? obj = values[0];
			num = ((obj is bool && (bool)obj) ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		double available = ((values.Length > 1 && values[1] is double h) ? h : 0.0);
		double m;
		double min = (double.TryParse(parameter?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out m) ? m : 0.0);
		return (num == 0 || !(available >= min)) ? Visibility.Collapsed : Visibility.Visible;
	}

	public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture)
	{
		throw new NotSupportedException();
	}
}
