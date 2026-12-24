namespace Ztrata.Data;

/// <summary>Add this to a model to keep its row when it is deleted. Queries leave it out from then on.</summary>
public interface ISoftDeletes
{
    /// <summary>When the model was deleted, in UTC, or null if it hasn't been.</summary>
    DateTime? DeletedAt { get; set; }
}
