namespace Ztrata.Validation;

/// <summary>
/// Marks a request body with rules that attributes can't express. It needs a <c>ValidateAsync</c> method that returns a task.
/// Its parameters are a <see cref="ValidationErrors"/> to add errors to, services, and optionally a <see cref="CancellationToken"/>.
/// </summary>
/// <remarks>It is only called once the rules in attributes have passed, including those of nested objects.</remarks>
public interface IShouldValidate;
