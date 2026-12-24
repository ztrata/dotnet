using Ztrata.DependencyInjection;

namespace Ztrata.Kitchen.Services;

public interface IGreeter
{
    string Greet();
}

[Scoped]
public class Greeter : IGreeter
{
    public string Greet() => "Hello from Ztrata";
}
