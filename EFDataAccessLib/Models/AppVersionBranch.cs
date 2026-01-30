using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace EFDataAccessLib.Models;

// One row = "this AppVersion exists on this Branch"
[Index(nameof(BranchId), nameof(AppVersionId), IsUnique = true)]
public class AppVersionBranch
{
    // Composite key configured in Fluent API (recommended).

    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;

    public int AppVersionId { get; set; }
    public AppVersion AppVersion { get; set; } = null!;

    // Metadata about when/how it got to that branch
    public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;

    // If this was "promoted" from another branch, keep provenance
    public int? PromotedFromBranchId { get; set; }
    public Branch? PromotedFromBranch { get; set; }

    [MaxLength(2000)]
    public string? Note { get; set; }

    // IMPORTANT: "production" is usually branch-specific, not version-global
    public bool IsProductionOnThisBranch { get; set; } = false;
}
