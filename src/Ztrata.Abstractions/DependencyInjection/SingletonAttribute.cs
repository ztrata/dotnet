namespace Ztrata.DependencyInjection;

/// <summary>
/// Registers a class with one instance for the lifetime of the app.
/// It can be resolved as itself or as any non-<c>System</c> interface it implements.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class SingletonAttribute : Attribute;
