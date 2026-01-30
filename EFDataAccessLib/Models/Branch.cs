using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EFDataAccessLib.Models;

[Index(nameof(Name), IsUnique = true)]
public class Branch
{
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!; // "main", "dev", "release/1.1", etc.

    [MaxLength(200)]
    public string? Description { get; set; }

    // Optional: git-like hierarchy
    public int? ParentBranchId { get; set; }
    public Branch? ParentBranch { get; set; }
    public IList<Branch> Children { get; set; } = [];

    public ICollection<AppVersionBranch> AppVersions { get; set; } = new List<AppVersionBranch>();
    public ICollection<ApplicationBranch> Applications { get; set; } = new List<ApplicationBranch>();

}
