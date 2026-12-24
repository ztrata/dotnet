namespace Ztrata.DependencyInjection;

/// <summary>
/// Registers a class with a new instance every time it is resolved.
/// It can be resolved as itself or as any non-<c>System</c> interface it implements.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class TransientAttribute : Attribute;
