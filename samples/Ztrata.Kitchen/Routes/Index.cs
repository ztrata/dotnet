using Ztrata.Kitchen.Services;

namespace Ztrata.Kitchen.Routes;

public static class Home
{
    public static string Get(IGreeter greeter) => greeter.Greet();
}
