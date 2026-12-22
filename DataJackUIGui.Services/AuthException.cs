using System;

namespace DataJackUIGui.Services;

public class AuthException : Exception
{
	public AuthException(string message)
		: base(message)
	{
	}
}
