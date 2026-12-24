namespace Ztrata.DependencyInjection;

/// <summary>Marks a class for registration with a scoped lifetime.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ScopedAttribute : Attribute;
