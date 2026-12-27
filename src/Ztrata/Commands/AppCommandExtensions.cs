using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ztrata.Commands;

public static class AppCommandExtensions
{
    /// <summary>Lets the <c>ztrata</c> tool run a command in the app. It is only created if it is the one that was asked for.</summary>
    /// <param name="services">The app's services.</param>
    /// <param name="name">What the command is called in the tool, such as <c>db:seed</c>.</param>
    public static IServiceCollection AddAppCommand<TCommand>(this IServiceCollection services, string name)
        where TCommand : class, IAppCommand
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(name);
        services.TryAddKeyedSingleton<IAppCommand, TCommand>(name);
        return services;
    }
}
