namespace Ztrata.Commands;

/// <summary>Stops a command with an error message, and without a stack trace.</summary>
public sealed class AppCommandException(string message) : Exception(message);
