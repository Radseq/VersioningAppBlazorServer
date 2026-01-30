using EFDataAccessLib.Models;
using Microsoft.CodeAnalysis.Operations;
using VersioningAppBlazorServer.Components;
using VersioningAppBlazorServer.Components.Pages.Branches.Models;
using VersioningAppBlazorServer.Models;
using VersioningAppBlazorServer.Models.UI;

namespace VersioningAppBlazorServer.Utils;

public static class Mappers
{
    public static ApplicationView MapApplication_to_ApplicationView(ApplicationDTO app)
    {
        return new ApplicationView()
        {
            Id = app.Id,
            Name = app.Name,
            Description = app.Description,
            Versions = app.Versions.ConvertAll(Copies.Copy)
        };
    }

    public static EFDataAccessLib.Models.AppCompatibility MapToDB(AppCompatibilityDTO appCompatibility)
    {
        return new EFDataAccessLib.Models.AppCompatibility()
        {
            SourceVersionId = appCompatibility.VersionId,
            TargetVersionId = appCompatibility.CompatibleWithVersionId
        };
    }

    public static EFDataAccessLib.Models.AppVersion MapToDB(AppVersionDTO appVersion)
    {
        return new EFDataAccessLib.Models.AppVersion()
        {
            Major = appVersion.Major,
            Minor = appVersion.Minor,
            Patch = appVersion.Patch,
            Description = appVersion.Description,
            ApplicationId = appVersion.AppId,
            CompatibilityTargetVersions = appVersion.Compatibilities.ToList().ConvertAll(MapToDB)
        };
    }
    public static AppVersionDTO MapToDTO(EFDataAccessLib.Models.AppVersion appVersion, bool isProduction)
    {
        return new AppVersionDTO()
        {
            AppId = appVersion.ApplicationId,
            Id = appVersion.Id,
            Major = appVersion.Major,
            Minor = appVersion.Minor,
            Patch = appVersion.Patch,
            Description = appVersion.Description,
            IsProduction = isProduction,
            Compatibilities = appVersion.CompatibilitySourceVersions.ToList().ConvertAll(MapToDTO)
        };
    }

    public static AppVersionDTO MapToDTO(EFDataAccessLib.Models.AppVersionBranch appVersionBranch)
    {
        return MapToDTO(appVersionBranch.AppVersion, appVersionBranch.IsProductionOnThisBranch);
    }

    public static AppCompatibilityDTO MapToDTO(EFDataAccessLib.Models.AppCompatibility appCompatibility)
    {
        return new AppCompatibilityDTO()
        {
            Id = appCompatibility.Id,
            CompatibleWithVersionId = appCompatibility.TargetVersionId,
            VersionId = appCompatibility.SourceVersionId
        };
    }

    public static ApplicationDTO MapToDTO(EFDataAccessLib.Models.Application app, int branchId)
    {
        return new ApplicationDTO()
        {
            Id = app.Id,
            Name = app.Name,
            Description = app.Description!,
            Versions = app.AppVersions.ToList().ConvertAll(x => MapToDTO(x, false)),
            BranchId = branchId
        };
    }


    public static ApplicationDTO MapToDTO(EFDataAccessLib.Models.ApplicationBranch app)
    {
        return MapToDTO(app.Application, app.BranchId);
    }

    public static List<DropDownItem> MapToDroDown(List<BranchDto> dtos)
    {
        static DropDownItem Map(BranchDto dto)
        {
            return new DropDownItem()
            {
                Id = dto.Id,
                Value = dto.Name
            };
        }

        return dtos.ConvertAll(Map);
    }
}
