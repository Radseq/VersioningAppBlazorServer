using VersioningAppBlazorServer.Components.Pages.Branches.Models;

namespace VersioningAppBlazorServer.Components.Pages.Branches.Utils;

public static class BranchMappers
{
    public static EFDataAccessLib.Models.Branch MapToDB(BranchDto dto)
    {
        return new EFDataAccessLib.Models.Branch()
        {
            Description = dto.Description,
            Name = dto.Name,
            ParentBranchId = dto.Parent?.Id,
        };
    }

    public static BranchDto MapToDTO(EFDataAccessLib.Models.Branch db)
    {
        return new BranchDto()
        {
            Description = db.Description ?? string.Empty,
            Id = db.Id,
            Name = db.Name,
            Parent = db.ParentBranch != null ? MapToDTO(db.ParentBranch) : null
        };
    }

    public static BranchDto MapToDTO(EFDataAccessLib.Models.AppVersionBranch db)
    {
        return new BranchDto()
        {
            Description = db.Branch.Description ?? string.Empty,
            Id = db.Branch.Id,
            Name = db.Branch.Name,
            Parent = db.Branch.ParentBranch != null ? MapToDTO(db.Branch.ParentBranch) : null
        };
    }
}
