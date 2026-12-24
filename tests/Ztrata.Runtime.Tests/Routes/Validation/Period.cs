using System.ComponentModel.DataAnnotations;

namespace Ztrata.Runtime.Tests.Routes.Validation;

public record Period([Range(1, 10)] int Start, int End) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (End < Start)
        {
            yield return new("It ends before it starts.", [nameof(End)]);
        }
    }
}

public static class PeriodRoute
{
    public static void Post(Period period)
    {
    }

    public static string Put(Period? period) => period is null ? "none" : "some";
}
