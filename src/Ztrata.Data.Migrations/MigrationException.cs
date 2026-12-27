namespace Ztrata.Data.Migrations;

/// <summary>A problem with migrations that the message alone explains.</summary>
internal sealed class MigrationException(string message, Exception? innerException = null)
    : InvalidOperationException(message, innerException);
