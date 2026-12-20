using System;

namespace FMSuperScout;

internal sealed class ReaderLog
{
	public void LogInfo(object message)
	{
		Console.Error.WriteLine(message);
	}

	public void LogWarning(object message)
	{
		Console.Error.WriteLine(message);
	}

	public void LogError(object message)
	{
		Console.Error.WriteLine(message);
	}
}
