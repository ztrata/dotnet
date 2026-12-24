namespace Ztrata.Cli;

/// <summary>A problem the user can fix. Only the message is shown.</summary>
internal sealed class CliException(string message) : Exception(message);
