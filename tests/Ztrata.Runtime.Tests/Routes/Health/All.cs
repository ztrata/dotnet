using Microsoft.AspNetCore.Authorization;
using Ztrata.Health;

namespace Ztrata.Runtime.Tests.Routes.Health;

[Authorize]
[HealthChecks]
public static class AllHealth;
