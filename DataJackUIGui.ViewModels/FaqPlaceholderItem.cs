using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;

namespace DataJackUIGui.ViewModels;

public class FaqPlaceholderItem : ObservableObject
{
	[ObservableProperty]
	private string _category = "";

	[ObservableProperty]
	private string _question = "";

	[ObservableProperty]
	private string _answer = "";

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string Category
	{
		get
		{
			return _category;
		}
		[MemberNotNull("_category")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_category, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Category);
				_category = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Category);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string Question
	{
		get
		{
			return _question;
		}
		[MemberNotNull("_question")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_question, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Question);
				_question = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Question);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string Answer
	{
		get
		{
			return _answer;
		}
		[MemberNotNull("_answer")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_answer, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Answer);
				_answer = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Answer);
			}
		}
	}
}
