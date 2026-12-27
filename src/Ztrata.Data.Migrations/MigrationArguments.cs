using Ztrata.Commands;

namespace Ztrata.Data.Migrations;

/// <summary>What was passed to a command, by the <c>ztrata</c> tool or by whoever runs a published app.</summary>
internal sealed record MigrationArguments(string? Context, bool Seed)
{
    public static MigrationArguments Parse(IReadOnlyList<string> arguments, bool canSeed)
    {
        string? context = null;
        var seed = false;
        for (var i = 0; i < arguments.Count; i++)
        {
            switch (arguments[i])
            {
                case "--context" when i + 1 < arguments.Count:
                    context = arguments[++i];
                    break;
                case "--context":
                    throw new AppCommandException("--context needs the class name of a DbContext.");
                case "--seed" when canSeed:
                    seed = true;
                    break;
                default:
                    throw new AppCommandException($"'{arguments[i]}' is not an option of this command.");
            }
        }

        return new(context, seed);
    }
}
