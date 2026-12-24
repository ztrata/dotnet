using System.CommandLine;

namespace Ztrata.Cli.Commands;

/// <summary>A command that reports a <see cref="CliException"/> as a short error message.</summary>
internal abstract class ZtrataCommand : Command
{
    protected ZtrataCommand(string name, string description) : base(name, description) =>
        SetAction(async (result, cancellationToken) =>
        {
            try
            {
                await RunAsync(result, cancellationToken);
                return 0;
            }
            catch (Exception exception) when (exception is CliException or IOException or UnauthorizedAccessException)
            {
                await result.InvocationConfiguration.Error.WriteLineAsync(exception.Message);
                return 1;
            }
        });

    protected abstract Task RunAsync(ParseResult result, CancellationToken cancellationToken);
}
