using Ztrata.Health;

namespace Ztrata.Runtime.Tests.Routes.Health;

[HealthChecks(Except = ["broken"])]
public static class HealthIndex;
