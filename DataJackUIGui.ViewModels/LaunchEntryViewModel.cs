using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using DataJackUIGui.Services.AppInfo;

namespace DataJackUIGui.ViewModels;

public class LaunchEntryViewModel : ObservableObject
{
	[ObservableProperty]
	[NotifyPropertyChangedFor("Title")]
	private string _executable;

	[ObservableProperty]
	[NotifyPropertyChangedFor("Subtitle")]
	private string _arguments;

	[ObservableProperty]
	private string _workingDir;

	[ObservableProperty]
	[NotifyPropertyChangedFor("Title")]
	private string _description;

	[ObservableProperty]
	private string _type;

	[ObservableProperty]
	[NotifyPropertyChangedFor("Subtitle")]
	private string _osList;

	[ObservableProperty]
	private string _osArch;

	[ObservableProperty]
	private string _betaKey;

	[ObservableProperty]
	private string _ownsDlc;

	public string Index { get; set; }

	public string SourceIndex { get; set; }

	public string Title
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(Description))
			{
				return Description;
			}
			return Executable;
		}
	}

	public string Subtitle => string.Join("  ·  ", new string?[3]
	{
		string.IsNullOrWhiteSpace(Executable) ? null : Executable,
		string.IsNullOrWhiteSpace(Arguments) ? null : Arguments,
		string.IsNullOrWhiteSpace(OsList) ? null : OsList
	}.Where((string? s) => s != null));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string Executable
	{
		get
		{
			return _executable;
		}
		[MemberNotNull("_executable")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_executable, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Executable);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Title);
				_executable = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Executable);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Title);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string Arguments
	{
		get
		{
			return _arguments;
		}
		[MemberNotNull("_arguments")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_arguments, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Arguments);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Subtitle);
				_arguments = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Arguments);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Subtitle);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string WorkingDir
	{
		get
		{
			return _workingDir;
		}
		[MemberNotNull("_workingDir")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_workingDir, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.WorkingDir);
				_workingDir = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.WorkingDir);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string Description
	{
		get
		{
			return _description;
		}
		[MemberNotNull("_description")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_description, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Description);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Title);
				_description = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Description);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Title);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string Type
	{
		get
		{
			return _type;
		}
		[MemberNotNull("_type")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_type, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Type);
				_type = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Type);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string OsList
	{
		get
		{
			return _osList;
		}
		[MemberNotNull("_osList")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_osList, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.OsList);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Subtitle);
				_osList = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.OsList);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Subtitle);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string OsArch
	{
		get
		{
			return _osArch;
		}
		[MemberNotNull("_osArch")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_osArch, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.OsArch);
				_osArch = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.OsArch);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string BetaKey
	{
		get
		{
			return _betaKey;
		}
		[MemberNotNull("_betaKey")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_betaKey, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.BetaKey);
				_betaKey = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.BetaKey);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string OwnsDlc
	{
		get
		{
			return _ownsDlc;
		}
		[MemberNotNull("_ownsDlc")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_ownsDlc, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.OwnsDlc);
				_ownsDlc = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.OwnsDlc);
			}
		}
	}

	public LaunchEntryViewModel(LaunchOption option)
	{
		Index = option.Index;
		SourceIndex = option.SourceIndex;
		_executable = option.Executable;
		_arguments = option.Arguments;
		_workingDir = option.WorkingDir;
		_description = option.Description;
		_type = option.Type;
		_osList = option.OsList;
		_osArch = option.OsArch;
		_betaKey = option.BetaKey;
		_ownsDlc = option.OwnsDlc;
	}

	public LaunchOption ToOption()
	{
		return new LaunchOption
		{
			Index = Index,
			SourceIndex = SourceIndex,
			Executable = Executable.Trim(),
			Arguments = Arguments.Trim(),
			WorkingDir = WorkingDir.Trim(),
			Description = Description.Trim(),
			Type = Type.Trim(),
			OsList = OsList.Trim(),
			OsArch = OsArch.Trim(),
			BetaKey = BetaKey.Trim(),
			OwnsDlc = OwnsDlc.Trim()
		};
	}
}
