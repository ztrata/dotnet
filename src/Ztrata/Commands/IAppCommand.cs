namespace Ztrata.Commands;

/// <summary>
/// Something the <c>ztrata</c> tool can ask an app to do in place of running, such as <c>db:seed</c>.
/// Packages register theirs as a singleton <see cref="IAppCommand"/>, and add a command to the tool that asks for it by name.
/// </summary>
public interface IAppCommand
{
    /// <summary>What the command is called in the tool, such as <c>db:seed</c>.</summary>
    string Name { get; }

    /// <summary>
    /// Runs once <c>Program.cs</c> has set everything up. The server and other hosted services never start.
    /// Throw an <see cref="AppCommandException"/> for problems that the message alone explains.
    /// </summary>
    /// <returns>The exit code of the app, which is 0 if all went well.</returns>
    Task<int> RunAsync(AppCommandContext context, CancellationToken cancellationToken);
}
