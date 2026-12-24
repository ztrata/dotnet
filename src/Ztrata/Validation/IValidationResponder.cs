using System.ComponentModel;
using Microsoft.AspNetCore.Http;

namespace Ztrata.Validation;

/// <summary>
/// Set as a feature of a request to answer it in another way than a 400 when it isn't valid.
/// Used by other Ztrata packages. Not meant to be used from your own code.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IValidationResponder
{
    /// <summary>Writes the response, or returns false to leave that to Ztrata.</summary>
    /// <param name="errors">The messages for each JSON path.</param>
    ValueTask<bool> TryRespondAsync(HttpContext context, IReadOnlyDictionary<string, string[]> errors);
}
