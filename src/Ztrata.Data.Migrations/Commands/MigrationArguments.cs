using System.Globalization;
using Ztrata.Commands;

namespace Ztrata.Data.Migrations;

/// <summary>What was passed to a command, by the <c>ztrata</c> tool or by whoever runs a published app.</summary>
internal sealed record MigrationArguments(string? Context, bool Seed, int Step)
{
    public static MigrationArguments Parse(IReadOnlyList<string> arguments, bool canSeed = false, bool canStep = false)
    {
        string? context = null;
        var seed = false;
        var step = 1;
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
                case "--step" when canStep:
                    if (i + 1 == arguments.Count
                        || !int.TryParse(arguments[++i], NumberStyles.None, CultureInfo.InvariantCulture, out step)
                        || step < 1)
                    {
                        throw new AppCommandException("--step needs a whole number that is 1 or more.");
                    }

                    break;
                default:
                    throw new AppCommandException($"'{arguments[i]}' is not an option of this command.");
            }
        }

        return new(context, seed, step);
    }
}
