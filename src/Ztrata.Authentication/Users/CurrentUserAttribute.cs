namespace Ztrata.Authentication;

/// <summary>
/// Put this on a parameter of a route to get the user who is signed in. If nobody is, pages redirect to the login page and other
/// requests get a 401, unless the parameter can be null.
/// </summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class CurrentUserAttribute : Attribute;
