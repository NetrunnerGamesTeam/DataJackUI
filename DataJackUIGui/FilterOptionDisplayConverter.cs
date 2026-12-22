using System;
using System.Globalization;
using System.Windows.Data;
using DataJackUIGui.Resources;

namespace DataJackUIGui;

public class FilterOptionDisplayConverter : IValueConverter
{
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		string? s = value as string;
		string result;
		switch (s)
		{
		case "Any":
			result = Strings.Manage_Opt_Any;
			goto IL_023c;
		case "Free":
			result = Strings.Manage_Opt_Free;
			goto IL_023c;
		case "Paid":
			result = Strings.Manage_Opt_Paid;
			goto IL_023c;
		case "Hide adult":
			result = Strings.Manage_Content_HideAdult;
			goto IL_023c;
		case "Adult only":
			result = Strings.Manage_Content_AdultOnly;
			goto IL_023c;
		case "Recently added":
			result = Strings.Manage_Sort_RecentlyAdded;
			goto IL_023c;
		case "Name (A–Z)":
			result = Strings.Manage_Sort_NameAZ;
			goto IL_023c;
		case "Release date (newest)":
			result = Strings.Manage_Sort_ReleaseNewest;
			goto IL_023c;
		case "Metacritic":
			result = Strings.Manage_Sort_Metacritic;
			goto IL_023c;
		case "A to Z":
			result = Strings.Fixes_Sort_AZ;
			goto IL_023c;
		case "Z to A":
			result = Strings.Fixes_Sort_ZA;
			goto IL_023c;
		case "All":
			result = Strings.Manage_PageSize_All;
			goto IL_023c;
		default:
			result = s;
			goto IL_023c;
		case null:
			{
				return value;
			}
			IL_023c:
			return result;
		}
	}

	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		throw new NotSupportedException();
	}
}
