using Microsoft.Extensions.Hosting;

namespace Ztrata.Commands;

/// <summary>What an <see cref="IAppCommand"/> was asked to do.</summary>
public sealed class AppCommandContext
{
    private readonly IHostEnvironment _environment;

    /// <summary>Asks for a command from code, such as from another command or a test.</summary>
    public AppCommandContext(IHostEnvironment environment, IReadOnlyList<string> arguments, bool isForced)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(arguments);
        _environment = environment;
        Arguments = arguments;
        IsForced = isForced;
    }

    public IReadOnlyList<string> Arguments { get; }

    /// <summary>Whether <c>--force</c> was passed.</summary>
    public bool IsForced { get; }

    /// <summary>Stops the command in Production, unless <c>--force</c> was passed. Call this before changing anything.</summary>
    /// <param name="action">Completes "Use --force to ... anyway", such as "seed its database".</param>
    public void RequireForceInProduction(string action)
    {
        if (_environment.IsProduction() && !IsForced)
        {
            throw new AppCommandException($"The app is running in Production. Use --force to {action} anyway.");
        }
    }
}
