using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using DataJackUIGui.Services.GameData;

namespace DataJackUIGui.ViewModels;

public class StatRowViewModel : ObservableObject
{
	private double _original;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsDirty", new string[] { "IsValid" })]
	private string _text;

	public StatInfo Info { get; }

	public double? Parsed
	{
		get
		{
			if (!double.TryParse(Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var result) && !double.TryParse(Text, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
			{
				return null;
			}
			if (!Info.IsFloat && result != Math.Floor(result))
			{
				return null;
			}
			return result;
		}
	}

	public bool IsValid => Parsed.HasValue;

	public bool IsDirty
	{
		get
		{
			if (Parsed.HasValue)
			{
				return Parsed.Value != _original;
			}
			return false;
		}
	}

	public bool IsReadOnly => Info.Protected;

	public string ApiName => Info.ApiName;

	public string DisplayName
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(Info.Name))
			{
				return Info.Name;
			}
			return Info.ApiName;
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string Text
	{
		get
		{
			return _text;
		}
		[MemberNotNull("_text")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_text, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Text);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsDirty);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsValid);
				_text = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Text);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsDirty);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsValid);
			}
		}
	}

	public StatRowViewModel(StatInfo info)
	{
		Info = info;
		_original = info.Value;
		_text = info.Value.ToString(CultureInfo.CurrentCulture);
	}

	public void Reset()
	{
		Text = _original.ToString(CultureInfo.CurrentCulture);
	}

	public void AcceptChanges()
	{
		if (Parsed.HasValue)
		{
			_original = Parsed.Value;
			OnPropertyChanged("IsDirty");
		}
	}
}
