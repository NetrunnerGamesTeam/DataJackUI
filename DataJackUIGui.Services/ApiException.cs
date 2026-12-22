using System;
using System.Net;

namespace DataJackUIGui.Services;

public class ApiException(string message, HttpStatusCode? status = null) : Exception(message)
{
	public HttpStatusCode? Status { get; } = status;
}
