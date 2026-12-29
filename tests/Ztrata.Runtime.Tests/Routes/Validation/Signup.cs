using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Ztrata.Validation;

namespace Ztrata.Runtime.Tests.Routes.Validation;

public class TakenNames
{
    public Task<bool> ContainsAsync(string name, CancellationToken cancellationToken) => Task.FromResult(name == "taken");
}

public record Signup(
    [Required, StringLength(10)] string Name,
    [property: JsonPropertyName("e_mail"), EmailAddress] string? Email = null,
    [Display(Name = "Age in years"), Range(18, 120)] int Age = 18,
    Address? Address = null,
    List<Item>? Items = null,
    Dictionary<string, Item>? Named = null,
    ImmutableArray<Item> Fixed = default,
    Pet? Pet = null) : IShouldValidate
{
    public async Task ValidateAsync(ValidationErrors errors, TakenNames names, CancellationToken cancellationToken)
    {
        if (await names.ContainsAsync(Name, cancellationToken))
        {
            errors.Add(nameof(Name), "That name is taken.");
            errors.Add(nameof(Email), "Try another.");
            errors.Add("Could not sign up.");
        }

        if (Name == "keyed")
        {
            foreach (var key in Named!.Keys)
            {
                errors.Add($"{nameof(Named)}[{key}]", "That key is taken.");
            }
        }
    }
}

public class Address
{
    [Required]
    public string? City { get; set; }

    /// <summary>The type contains itself, which must not send the generator round in circles.</summary>
    public Address? Previous { get; set; }
}

public record struct Item([Range(1, 5)] int Count);

[JsonDerivedType(typeof(Cat), "cat")]
public abstract class Pet
{
    [Required]
    public virtual string? Name { get; set; }
}

public class Cat : Pet
{
    [Range(0, 9)]
    public int Lives { get; set; }

    public override string? Name { get; set; }
}

public static class SignupRoute
{
    public static string Get([Range(1, 100)] int page = 1, [MinLength(3)] string? search = null) => $"{page} {search}";

    public static string Post(Signup signup) => signup.Name;

    public static int Put([MinLength(1)] List<Item> items) => items.Count;
}
