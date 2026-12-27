namespace Ztrata.Runtime.Tests;

/// <summary>Stands in for a database that several servers share. It only keeps text, never the job objects.</summary>
public sealed class JobStore(TimeProvider clock)
{
    public DateTime Now => clock.GetUtcNow().UtcDateTime;

    public Lock Lock { get; } = new();

    public List<Row> Rows { get; } = [];

    public List<(string Name, string Error)> Failed { get; } = [];

    public sealed class Row
    {
        public required string Id { get; init; }

        public required string Name { get; init; }

        public required string Data { get; init; }

        public required Dictionary<string, string> Details { get; init; }

        public int Attempt { get; set; } = 1;

        public string? Token { get; set; }

        /// <summary>When it is due, or when its reservation runs out.</summary>
        public DateTime AvailableAt { get; set; }
    }
}
