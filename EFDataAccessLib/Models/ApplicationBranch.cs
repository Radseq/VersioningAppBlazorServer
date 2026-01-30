using Microsoft.EntityFrameworkCore;

namespace EFDataAccessLib.Models;

// One row = "this Application is allowed/exists on this Branch"
[Index(nameof(ApplicationId), nameof(BranchId), IsUnique = true)]
public class ApplicationBranch
{
    // Composite key configured in Fluent API (recommended).

    public int ApplicationId { get; set; }
    public Application Application { get; set; } = null!;

    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;

    // Optional metadata
    public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;

    // If you want to "disable" an app on a branch without deleting history
    public bool IsEnabled { get; set; } = true;

    //[MaxLength(2000)]
    //public string? Note { get; set; }
}
