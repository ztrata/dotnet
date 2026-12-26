using System.ComponentModel;
using System.Reflection.Metadata;
using Ztrata;

[assembly: MetadataUpdateHandler(typeof(HotReload))]

namespace Ztrata;

/// <summary>Tells Ztrata's packages when hot reload has changed the app's code. Not meant to be used from your own code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class HotReload
{
    /// <summary>Raised once the new code is in use. Handlers run in the order they were added, so routes are updated first.</summary>
    public static event Action? Applied;

    /// <summary>Called by .NET, which finds this method by its name.</summary>
    internal static void UpdateApplication(Type[]? types) => Applied?.Invoke();
}
