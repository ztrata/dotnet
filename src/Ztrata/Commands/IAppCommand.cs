namespace Ztrata.Commands;

/// <summary>
/// Something the <c>ztrata</c> tool can ask an app to do in place of running, such as <c>db:seed</c>.
/// Packages register theirs with <see cref="AppCommandExtensions.AddAppCommand"/>, and add a command to the tool that asks for it by name.
/// </summary>
public interface IAppCommand
{
    /// <summary>
    /// Runs once <c>Program.cs</c> has set everything up. The server and other hosted services never start.
    /// Throw an <see cref="AppCommandException"/> for problems that the message alone explains.
    /// </summary>
    /// <returns>The exit code of the app, which is 0 if all went well.</returns>
    Task<int> RunAsync(AppCommandContext context, CancellationToken cancellationToken);

    /// <summary>
    /// Throws an <see cref="AppCommandException"/> if the command already knows that it can't run, without changing anything.
    /// For commands that run another one after their own work. <see cref="RunAsync"/> still has to check for itself.
    /// Leave it empty if there is nothing to check.
    /// </summary>
    void Check(AppCommandContext context);
}
