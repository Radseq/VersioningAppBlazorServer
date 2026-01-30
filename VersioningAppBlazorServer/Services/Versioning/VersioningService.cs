using EFDataAccessLib.Models;
using EFDataAccessLib.Repos;
using EFDataAccessLib.Repos.Branches;
using EFDataAccessLib.Repos.Versioning;
using Newtonsoft.Json;
using ReturnTypeWrapper;
using VersioningAppBlazorServer.Components.Pages.Branches.Models;
using VersioningAppBlazorServer.Components.Pages.Branches.Utils;
using VersioningAppBlazorServer.Models;
using VersioningAppBlazorServer.Models.UI;
using VersioningAppBlazorServer.Utils;

namespace VersioningAppBlazorServer.Services.Versioning;

public class VersioningService : IVersioningService
{
    private readonly ILogger<VersioningService> logger;
    private readonly IRepoApplication repoApplication;
    private readonly IRepoAppVersion repoAppVersion;
    private readonly IRepoAppCompatibility repoAppCompatibility;
    private readonly IDatabaseTransactionOperation databaseTransactionOperation;
    private readonly IRepoBranch repoBranch;
    private readonly IRepoAppVersionBranch repoAppVersionBranch;
    private readonly IRepoApplicationBranch repoApplicationBranch;

    public VersioningService(ILogger<VersioningService> _logger, IRepoApplication _repoApplication,
        IRepoAppVersion _repoAppVersion, IRepoAppCompatibility _repoAppCompatibility,
        IRepoBranch _repoBranch, IRepoAppVersionBranch _repoAppVersionBranch,
        IRepoApplicationBranch _repoApplicationBranch,
        IDatabaseTransactionOperation _databaseTransactionOperation)
    {
        logger = _logger;
        repoApplication = _repoApplication;
        repoAppVersion = _repoAppVersion;
        repoAppCompatibility = _repoAppCompatibility;
        databaseTransactionOperation = _databaseTransactionOperation;
        repoBranch = _repoBranch;
        repoAppVersionBranch = _repoAppVersionBranch;
        repoApplicationBranch = _repoApplicationBranch;
    }

    public async Task<MessageResult<KeyValuePair<int, int>>> AddNewApplication(ApplicationDTO application)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(application.Name))
                return MessageResult<KeyValuePair<int, int>>.FailureErrorNumberExtract(ErrorList._204);

            var nameExists = await repoApplication.FirstOrDefaultAsync(x => x.Name.ToLower() == application.Name.ToLower());
            if (nameExists != null)
                return MessageResult<KeyValuePair<int, int>>.FailureErrorNumberExtract(ErrorList._203);

            await databaseTransactionOperation.StartAsync();

            var newApplication = await repoApplication.AddOneAsync(new Application()
            {
                Name = application.Name,
                Description = application.Description
            });

            if (application.BranchId > 0)
            {
                var branchVersion = await AddBranchApplication(application.BranchId);
                if (branchVersion is not null)
                    newApplication.Branches.Add(branchVersion);
            }

            await databaseTransactionOperation.SaveAsync();

            var versionId = 0;

            if (application.Versions.Count > 0)
            {
                var newAppVersion = Mappers.MapToDB(application.Versions[0]);
                newAppVersion.CompatibilitySourceVersions.Clear();
                newAppVersion.CompatibilityTargetVersions.Clear();
                newAppVersion.ApplicationId = newApplication.Id;

                var branchVersion = await AddBranchVersion(application.BranchId);
                if (branchVersion is not null)
                    newAppVersion.Branches.Add(branchVersion);

                newAppVersion = await repoAppVersion.AddOneAsync(newAppVersion);

                await databaseTransactionOperation.SaveAsync();

                versionId = newAppVersion.Id;

                foreach (var item in application.Versions[0].Compatibilities)
                {
                    var compAdd = Mappers.MapToDB(item);
                    compAdd.SourceVersionId = newAppVersion.Id;
                    var comp = await repoAppCompatibility.AddOneAsync(compAdd);
                }
            }

            await databaseTransactionOperation.SaveAsync();

            await databaseTransactionOperation.EndAsync();

            return MessageResult<KeyValuePair<int, int>>.Success(new KeyValuePair<int, int>(newApplication.Id, versionId));
        }
        catch (Exception ex)
        {
            await databaseTransactionOperation.RollBackAsync();

            logger.LogError(ex, "Can't add new application, json = {json}", JsonConvert.SerializeObject(application));
            return MessageResult<KeyValuePair<int, int>>.FailureErrorNumberExtract(ErrorList._201);
        }
    }

    private async Task<AppVersionBranch?> AddBranchVersion(int branchId)
    {
        if (branchId > 0)
        {
            var branch = await repoBranch.FirstOrDefaultAsync(x => x.Id == branchId);
            if (branch is not null)
            {
                return new AppVersionBranch()
                {
                    AddedAtUtc = DateTime.UtcNow,
                    BranchId = branch.Id,
                    IsProductionOnThisBranch = false,
                };
            }
            return null;
        }
        return null;
    }

    private async Task<ApplicationBranch?> AddBranchApplication(int branchId)
    {
        if (branchId > 0)
        {
            var branch = await repoBranch.FirstOrDefaultAsync(x => x.Id == branchId);
            if (branch is not null)
            {
                return new ApplicationBranch()
                {
                    AddedAtUtc = DateTime.UtcNow,
                    BranchId = branch.Id,
                    IsEnabled = true
                };
            }
            return null;
        }
        return null;
    }

    public async Task<MessageResult<int>> AddNewVersion(AppVersionDTO appVersion, bool doInheritCompatibilityOfPreviousVersions,
        bool updateThisVersionToAllOtherAppsUsingPreviousVersion, int productionBranchId)
    {
        try
        {
            var application = await repoApplication.GetByIdAsync(appVersion.AppId);
            if (application == null)
                return MessageResult<int>.FailureErrorNumberExtract(ErrorList._202);

            await databaseTransactionOperation.StartAsync();

            if (appVersion.IsProduction)
            {
                // at production we definitely not want this
                updateThisVersionToAllOtherAppsUsingPreviousVersion = false;
            }

            await databaseTransactionOperation.SaveAsync();

            var inheritAppCompatibilitiesVersionList = new List<int>();
            var previousVersionId = await repoAppVersion.MaxId(appVersion.AppId);

            // inherit
            if (doInheritCompatibilityOfPreviousVersions && (previousVersionId.HasValue && previousVersionId.Value > 0))
            {
                var getCompatibilitiesPreviousVersion = await repoAppCompatibility.GetWhereAsync(x => x.SourceVersionId == previousVersionId);

                var toAddCompatibilities = appVersion.Compatibilities.Select(x => x.CompatibleWithVersionId).ToList();

                var toAddCompatibilitiesVersions = await repoAppVersion.GetManyAsync(toAddCompatibilities);
                var toAddCompatibilitiesApps = toAddCompatibilitiesVersions.Select(x => x.Application);

                foreach (var item in getCompatibilitiesPreviousVersion)
                {
                    var toCompatibilityVersions = toAddCompatibilitiesApps.FirstOrDefault(x => x.Id == item.TargetVersion.ApplicationId);
                    if (toCompatibilityVersions == null)
                        inheritAppCompatibilitiesVersionList.Add(item.TargetVersionId);
                }
            }

            var newAppVersion = Mappers.MapToDB(appVersion);
            newAppVersion.CompatibilityTargetVersions.Clear();
            newAppVersion.CompatibilitySourceVersions.Clear();
            newAppVersion.ApplicationId = application.Id;

            if (appVersion.BranchId > 0)
            {
                var appBranch = application.Branches.FirstOrDefault(x => x.BranchId == appVersion.BranchId);
                if (appBranch == null)
                    return MessageResult<int>.FailureErrorNumberExtract(ErrorList._307);

                var branchVersion = await AddBranchVersion(appVersion.BranchId);
                if (branchVersion is not null)
                {
                    newAppVersion.Branches.Add(branchVersion);
                    await databaseTransactionOperation.SaveAsync();
                }
            }

            if (productionBranchId > 0 && appVersion.IsProduction == false)
            {
                var appBranch = application.Branches.FirstOrDefault(x => x.BranchId == productionBranchId);
                if (appBranch == null)
                {
                    var branchProd = await repoBranch.FirstOrDefaultAsync(x => x.Id == productionBranchId);
                    return MessageResult<int>.FailureErrorNumberExtract(ErrorList._600, [branchProd?.Name ?? string.Empty, application.Name]);
                }

                var branchVersion = await AddBranchVersion(productionBranchId);
                if (branchVersion is not null)
                    newAppVersion.Branches.Add(branchVersion);
            }

            newAppVersion = await repoAppVersion.AddOneAsync(newAppVersion);

            await databaseTransactionOperation.SaveAsync();

            if (appVersion.IsProduction && productionBranchId > 0)
            {
                var setProductionResult = await SetVersionToProduction(application.Id, newAppVersion.Id, appVersion.IsProduction, productionBranchId);
                if (setProductionResult.HasFailed)
                {
                    await databaseTransactionOperation.RollBackAsync();
                    return MessageResult<int>.Failure(setProductionResult.ErrorData!);
                }
            }

            foreach (var item in appVersion.Compatibilities)
            {
                var compAdd = Mappers.MapToDB(item);
                compAdd.SourceVersionId = newAppVersion.Id;
                var comp = await repoAppCompatibility.AddOneAsync(compAdd);
            }

            await databaseTransactionOperation.SaveAsync();

            foreach (var versionId in inheritAppCompatibilitiesVersionList)
            {
                var newCompatibility = new AppCompatibility()
                {
                    SourceVersionId = newAppVersion.Id,
                    TargetVersionId = versionId
                };
                var comp = await repoAppCompatibility.AddOneAsync(newCompatibility);
            }

            await databaseTransactionOperation.SaveAsync();

            if (updateThisVersionToAllOtherAppsUsingPreviousVersion && (previousVersionId.HasValue && previousVersionId.Value > 0))
            {
                var getCompatibilitiesPreviousVersion = await repoAppCompatibility.GetWhereAsync(x => x.TargetVersionId == previousVersionId);
                foreach (var item in getCompatibilitiesPreviousVersion ?? [])
                {
                    item.TargetVersionId = newAppVersion.Id;
                    repoAppCompatibility.Modify(item);
                }
                if (getCompatibilitiesPreviousVersion?.Count() > 0)
                    await databaseTransactionOperation.SaveAsync();
            }

            await databaseTransactionOperation.EndAsync();

            return MessageResult<int>.Success(newAppVersion.Id);
        }
        catch (Exception ex)
        {
            await databaseTransactionOperation.RollBackAsync();

            logger.LogError(ex, "Can't add new application version, json = {json}", JsonConvert.SerializeObject(appVersion));
            return MessageResult<int>.FailureErrorNumberExtract(ErrorList._301);
        }
    }

    public async Task<MessageResult> AddNewVersionCompatibilities(int versionId, List<AppCompatibilityDTO> compatibilities)
    {
        try
        {
            var applicationVersion = await repoAppVersion.GetByIdAsync(versionId);
            if (applicationVersion == null)
                return MessageResult.FailureErrorNumberExtract(ErrorList._302);

            foreach (var item in compatibilities)
            {
                var compAdd = Mappers.MapToDB(item);
                var comp = await repoAppCompatibility.AddOneAsync(compAdd);
            }
            await databaseTransactionOperation.SaveAsync();

            return MessageResult.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't add new application version compatibilities, " +
                "compatibilities json = {json}, versionId = {versionId}", JsonConvert.SerializeObject(compatibilities), versionId);
            return MessageResult.FailureErrorNumberExtract(ErrorList._401);
        }
    }

    public async Task<MessageResult> DeleteAppCompatibility(int appVersionId, int appVersionIdToDelete)
    {
        try
        {
            var compatibilityVersion = await repoAppCompatibility.FirstOrDefaultAsync(x => x.SourceVersionId == appVersionId &&
             x.TargetVersionId == appVersionIdToDelete);

            if (compatibilityVersion == null)
                return MessageResult.FailureErrorNumberExtract(ErrorList._403);

            repoAppCompatibility.Remove(compatibilityVersion);

            await databaseTransactionOperation.SaveAsync();

            return MessageResult.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't Delete App Compatibility app Version Id = {appVersionId}, " +
                "app Version Id To Delete = {appVersionIdToDelete}", appVersionId, appVersionIdToDelete);
            return MessageResult.FailureErrorNumberExtract(ErrorList._402);
        }
    }

    public async Task<MessageResult> DeleteApplication(int appId)
    {
        try
        {
            var application = await repoApplication.GetByIdAsync(appId);
            if (application == null)
                return MessageResult.FailureErrorNumberExtract(ErrorList._202);

            for (int i = 0; i < application.AppVersions.Count; i++)
            {
                var deleteResult = await DeleteApplicationVersion(application.AppVersions[i].Id);
                if (deleteResult.HasFailed)
                    return MessageResult.Failure(deleteResult.ErrorData!);
            }

            repoApplication.Remove(application);

            await databaseTransactionOperation.SaveAsync();

            return MessageResult.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't Delete Application, id = {id}", appId);
            return MessageResult.FailureErrorNumberExtract(ErrorList._205);
        }
    }

    public async Task<MessageResult> DeleteApplicationVersion(int appVersionId)
    {
        try
        {
            var appVersion = await repoAppVersion.GetByIdAsync(appVersionId);
            if (appVersion == null)
                return MessageResult.FailureErrorNumberExtract(ErrorList._302);

            var appVersions = await repoAppVersion.GetWhereAsync(x => x.ApplicationId == appVersion.ApplicationId);

            var appVersionsDesc = appVersions.OrderByDescending(x => x.Id);
            if (appVersionsDesc.Count() > 1)
            {
                var getCompatibilitiesPreviousVersion = await repoAppCompatibility.GetWhereAsync(x => x.TargetVersionId == appVersionId);
                foreach (var item in getCompatibilitiesPreviousVersion ?? [])
                {
                    item.TargetVersionId = appVersionsDesc.ElementAt(1).Id;
                    repoAppCompatibility.Modify(item);
                }
            }

            await databaseTransactionOperation.SaveAsync();


            repoAppCompatibility.RemoveRange(appVersion.CompatibilitySourceVersions);
            repoAppCompatibility.RemoveRange(appVersion.CompatibilityTargetVersions);
            repoAppVersion.Remove(appVersion);

            await databaseTransactionOperation.SaveAsync();

            return MessageResult.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't Delete Application version, id = {id}", appVersionId);
            return MessageResult.FailureErrorNumberExtract(ErrorList._303);
        }
    }

    //public async Task<MessageResult<IList<ApplicationDTO>>> GetAllApplicationsOfBranch(int branchId, int? excludeAppId)
    //{
    //    try
    //    {
    //        var applicationsDb = await repoApplicationBranch.GetWhereAsync(x => x.BranchId == branchId && x.ApplicationId != excludeAppId);

    //        List<ApplicationDTO> result = applicationsDb.ToList().ConvertAll(Mappers.MapToDTO);

    //        var appsIds = applicationsDb.Select(a => a.ApplicationId);

    //        var appVersions = await repoAppVersion.GetWhereAsync(x => appsIds.Contains(x.ApplicationId));

    //        foreach (var item in result)
    //        {
    //            var version = appVersions.Where(x => x.ApplicationId == item.Id);
    //            item.Versions = version.ToList().ConvertAll(x => Mappers.MapToDTO(x, false));
    //        }

    //        return MessageResult<IList<ApplicationDTO>>.Success(result);
    //    }
    //    catch (Exception ex)
    //    {
    //        logger.LogError(ex, "Can't get all Applications of branch {Id}", branchId);
    //        return MessageResult<IList<ApplicationDTO>>.FailureErrorNumberExtract(ErrorList._206);
    //    }
    //}

    public async Task<MessageResult<IList<ApplicationDTO>>> GetAllApplicationsOfBranch(int branchId, int? excludeAppId)
    {
        try
        {
            var applicationsDb = await repoApplicationBranch.GetWhereAsync(x => x.BranchId == branchId && x.ApplicationId != excludeAppId);

            List<ApplicationDTO> result = applicationsDb.ToList().ConvertAll(Mappers.MapToDTO);

            var appsIds = applicationsDb.Select(a => a.ApplicationId);

            var appVersions = await repoAppVersionBranch.GetWhereAsync(x => x.BranchId == branchId && appsIds.Contains(x.AppVersion.ApplicationId));

            foreach (var item in result)
            {
                var version = appVersions.Where(x => x.AppVersion.ApplicationId == item.Id);
                item.Versions = version.ToList().ConvertAll(Mappers.MapToDTO);
            }

            return MessageResult<IList<ApplicationDTO>>.Success(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't get all Applications of branch {Id}", branchId);
            return MessageResult<IList<ApplicationDTO>>.FailureErrorNumberExtract(ErrorList._206);
        }
    }

    public async Task<MessageResult<IList<ApplicationDTO>>> GetAllApplications()
    {
        try
        {
            var applicationsDb = await repoApplication.GetAllAsync();

            return MessageResult<IList<ApplicationDTO>>.Success(applicationsDb.ToList().ConvertAll(x => Mappers.MapToDTO(x, -1)));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't get all Applications");
            return MessageResult<IList<ApplicationDTO>>.FailureErrorNumberExtract(ErrorList._206);
        }
    }

    public async Task<MessageResult<List<DropDownItem>>> GetAllApplicationsNames()
    {
        try
        {
            var result = new List<DropDownItem>();

            var applicationsDb = await repoApplication.GetAllAsync();

            foreach (var item in applicationsDb)
            {
                result.Add(new DropDownItem()
                {
                    Id = item.Id,
                    Value = item.Name
                });
            }

            result = result.OrderBy(x => x.Value).ToList();

            return MessageResult<List<DropDownItem>>.Success(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't get all Applications Names");
            return MessageResult<List<DropDownItem>>.FailureErrorNumberExtract(ErrorList._207);
        }
    }

    public async Task<MessageResult<ApplicationDTO>> GetApplicationById(int id)
    {
        try
        {
            var application = await repoApplication.GetByIdAsync(id);
            if (application == null)
                return MessageResult<ApplicationDTO>.FailureErrorNumberExtract(ErrorList._202);

            application.AppVersions = application.AppVersions.OrderByDescending(x => x.Id).ToList();

            var versionIds = application.AppVersions.Select(x => x.Id);

            var versionBranches = await repoAppVersionBranch.GetWhereAsync(b => versionIds.Contains(b.AppVersionId));
            //if (versionBranches == null || !versionBranches.Any())
            //    return MessageResult<ApplicationDTO>.FailureErrorNumberExtract(ErrorList._202);

            var result = Mappers.MapToDTO(application, -1);

            foreach (var item in result.Versions)
            {
                item.IsProduction = versionBranches.FirstOrDefault(x => x.AppVersionId == item.Id)?.IsProductionOnThisBranch == true;
            }

            return MessageResult<ApplicationDTO>.Success(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't get Application by id = {id}", id);
            return MessageResult<ApplicationDTO>.FailureErrorNumberExtract(ErrorList._202);
        }
    }

    public async Task<MessageResult<AppVersionDTO>> GetAppVersion(int appVersionId)
    {
        try
        {
            var applicationVersion = await repoAppVersion.GetByIdAsync(appVersionId);
            if (applicationVersion == null)
                return MessageResult<AppVersionDTO>.FailureErrorNumberExtract(ErrorList._302);

            var versionBranch = await repoAppVersionBranch.FirstOrDefaultAsync(x => x.AppVersionId == appVersionId);

            return MessageResult<AppVersionDTO>.Success(Mappers.MapToDTO(applicationVersion, versionBranch?.IsProductionOnThisBranch ?? false));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't get Application version by id = {id}", appVersionId);
            return MessageResult<AppVersionDTO>.FailureErrorNumberExtract(ErrorList._302);
        }
    }

    public async Task<MessageResult<IList<ApplicationDTO>>> GetCompatibilityApplications(int appVersionId)
    {
        try
        {
            var applicationVersion = await repoAppVersion.GetByIdAsync(appVersionId);
            if (applicationVersion == null)
                return MessageResult<IList<ApplicationDTO>>.FailureErrorNumberExtract(ErrorList._302);

            var AppCompatibilities = await repoAppCompatibility.GetWhereAsync(x => x.SourceVersionId == appVersionId);
            var withCompatibleAppVersionIds = AppCompatibilities.Select(f => f.TargetVersionId).ToList();

            var versions = await repoAppVersion.GetManyAsync(withCompatibleAppVersionIds.ToList());
            var versionsIds = versions.Select(x => x.ApplicationId);
            var withCompatibleApps = await repoApplication.GetManyAsync(versionsIds.ToList());

            var versionsIdsFlat = withCompatibleApps
                .SelectMany(x => x.AppVersions)
                .Select(v => v.Id)
                .ToHashSet();

            var versionBranch = await repoAppVersionBranch.GetWhereAsync(x => versionsIdsFlat.Contains(x.AppVersionId));

            var versionsProductions = versionBranch.Where(a => a.IsProductionOnThisBranch).Select(x => x.AppVersionId);

            var result = withCompatibleApps.ToList().ConvertAll(x => Mappers.MapToDTO(x, -1));

            foreach (var app in result)
            {
                foreach (var version in app.Versions)
                {
                    version.IsProduction = versionsProductions.Contains(version.Id);
                }
            }

            return MessageResult<IList<ApplicationDTO>>.Success(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't Get Compatibility Applications by version by id = {id}", appVersionId);
            return MessageResult<IList<ApplicationDTO>>.FailureErrorNumberExtract(ErrorList._404);
        }
    }

    public async Task<MessageResult<IList<AppCompatibilityDTO>>> GetVersionCompatibilities(int appVersionId)
    {
        try
        {
            var applicationVersion = await repoAppVersion.GetByIdAsync(appVersionId);
            if (applicationVersion == null)
                return MessageResult<IList<AppCompatibilityDTO>>.FailureErrorNumberExtract(ErrorList._302);

            var AppCompatibilities = await repoAppCompatibility.GetWhereAsync(x => x.SourceVersionId == appVersionId);

            return MessageResult<IList<AppCompatibilityDTO>>.Success(AppCompatibilities.ToList().ConvertAll(Mappers.MapToDTO));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't Get Compatibility Applications by version by id = {id}", appVersionId);
            return MessageResult<IList<AppCompatibilityDTO>>.FailureErrorNumberExtract(ErrorList._404);
        }
    }

    public async Task<MessageResult<List<KeyValuePair<int, string>>>> GetSelectedAppVersions(int appId)
    {
        try
        {
            var application = await repoApplication.GetByIdAsync(appId);
            if (application == null)
                return MessageResult<List<KeyValuePair<int, string>>>.FailureErrorNumberExtract(ErrorList._202);

            var versions = application.AppVersions.ToList().ConvertAll(x => Mappers.MapToDTO(x, false));

            var result = new List<KeyValuePair<int, string>>();
            foreach (var appVersion in versions)
            {
                result.Add(new KeyValuePair<int, string>(appVersion.Id, appVersion.Version));
            }

            return MessageResult<List<KeyValuePair<int, string>>>.Success(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't Get Selected App Versions by app id = {id}", appId);
            return MessageResult<List<KeyValuePair<int, string>>>.FailureErrorNumberExtract(ErrorList._304);
        }
    }

    public async Task<MessageResult> UpgradeApplicationVersionCompatibility(int appId, int sourceAppVersionId, int oldVersionId, int newVersionId)
    {
        try
        {
            var app = await repoApplication.GetByIdAsync(appId);
            if (app == null)
                return MessageResult.FailureErrorNumberExtract(ErrorList._202);

            var oldAppVersionCompatibilities = await repoAppCompatibility.GetWhereAsync(x => x.SourceVersionId == sourceAppVersionId);

            var applicationVersionOld = await repoAppVersion.FirstOrDefaultAsync(x => x.ApplicationId == appId && x.Id == oldVersionId);
            if (applicationVersionOld == null)
                return MessageResult.FailureErrorNumberExtract(ErrorList._405);

            var applicationVersionNew = await repoAppVersion.FirstOrDefaultAsync(x => x.ApplicationId == appId && x.Id == newVersionId);
            if (applicationVersionNew == null)
                return MessageResult.FailureErrorNumberExtract(ErrorList._406);

            await databaseTransactionOperation.StartAsync();

            foreach (var item in oldAppVersionCompatibilities)
            {
                var targetVersionId = app.AppVersions.FirstOrDefault(x => x.Id == item.TargetVersionId);
                if (targetVersionId != null)
                    repoAppCompatibility.Remove(item);
            }
            await databaseTransactionOperation.SaveAsync();

            await repoAppCompatibility.AddOneAsync(new AppCompatibility()
            {
                SourceVersionId = sourceAppVersionId,
                TargetVersionId = newVersionId
            });

            await databaseTransactionOperation.SaveAsync();

            await databaseTransactionOperation.EndAsync();

            return MessageResult.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't Upgrade application id = {appId}, compatibility version id = {oldVersionId}" +
                " to new version id = {newVersionId}", appId, oldVersionId, newVersionId);
            return MessageResult.FailureErrorNumberExtract(ErrorList._407);
        }
    }

    public async Task<MessageResult> DowngradeApplicationVersionCompatibility(int appId, int oldVersionId, int newVersionId)
    {
        try
        {
            var applicationVersionOld = await repoAppVersion.FirstOrDefaultAsync(x => x.ApplicationId == appId && x.Id == oldVersionId);
            if (applicationVersionOld == null)
                return MessageResult.FailureErrorNumberExtract(ErrorList._405);

            var applicationVersionNew = await repoAppVersion.FirstOrDefaultAsync(x => x.ApplicationId == appId && x.Id == newVersionId);
            if (applicationVersionNew == null)
                return MessageResult.FailureErrorNumberExtract(ErrorList._406);

            var oldAppVersionCompatibility = applicationVersionOld.CompatibilitySourceVersions.FirstOrDefault(x => x.SourceVersionId == oldVersionId);
            if (oldAppVersionCompatibility != null)
            {
                oldAppVersionCompatibility.SourceVersionId = oldVersionId;
                repoAppCompatibility.Modify(oldAppVersionCompatibility);
            }

            await databaseTransactionOperation.SaveAsync();

            return MessageResult.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't Upgrade application id = {appId}, compatibility version id = {oldVersionId}" +
                " to new version id = {newVersionId}", appId, oldVersionId, newVersionId);
            return MessageResult.FailureErrorNumberExtract(ErrorList._407);
        }
    }

    public async Task<MessageResult<IList<ViewChangelog>>> LoadLastChangelogs(int appId, int versionId)
    {
        try
        {
            var lastVersions = await repoAppVersion.GetLastVersionsUntil(appId, versionId, 10);

            var result = new List<ViewChangelog>();

            foreach (var item in lastVersions)
            {
                result.Add(new ViewChangelog()
                {
                    ChangelogText = item.Description,
                    Version = $"{item.Major}.{item.Minor}.{item.Patch}"
                });
            }

            return MessageResult<IList<ViewChangelog>>.Success(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't get last changelogs app id = {appId}, up to version Id = {versionId}", appId, versionId);
            return MessageResult<IList<ViewChangelog>>.FailureErrorNumberExtract(ErrorList._305);
        }
    }

    // Marks (or unmarks) a given application version as "Production" on each branch where that version exists.
    //
    // Behavior is per-branch (IsProductionOnThisBranch):
    // - If isProduction == true:
    //   * For each branch that contains the target version (versionId), the function sets that version as Production (true)
    //     and ensures all other versions on the same branch are set to non-Production (false).
    //   * This guarantees that on a given branch there is at most one Production version.
    //
    // - If isProduction == false:
    //   * Only applies when the target version is currently Production (true) on that branch.
    //   * The function unmarks the target version (sets it to false) and then assigns Production (true) to the "latest"
    //     version on that same branch.
    //   * "Latest" is determined by semantic version ordering using the AppVersion fields:
    //       1) Major (highest wins)
    //       2) Minor (highest wins)
    //       3) Patch (highest wins)
    //
    // If the target version is not found for the given appId, or if there is no other version available on the branch
    // to become Production when unmarking, the function returns a failure result (ErrorList._306).
    //
    // Finally, all changes are persisted in a single save operation; any exception is logged and returns the same failure.
    public async Task<MessageResult> SetVersionToProduction(
        int appId,
        int versionId,
        bool isProduction,
        int productionBranchId)
    {
        try
        {
            // 1) Load versions for the app
            var versions = await repoAppVersion.GetWhereAsync(v => v.ApplicationId == appId);
            if (versions == null || !versions.Any())
                return MessageResult.FailureErrorNumberExtract(ErrorList._306);

            var app = await repoApplication.FirstOrDefaultAsync(x => x.Id == appId);

            var branchProduction = await repoBranch.FirstOrDefaultAsync(x => x.Id == productionBranchId);

            var appBranch = await repoApplicationBranch.FirstOrDefaultAsync(x => x.ApplicationId == appId && x.BranchId == productionBranchId);
            if (appBranch is null)
                return MessageResult.FailureErrorNumberExtract(ErrorList._500, [branchProduction?.Name ?? string.Empty, app?.Name ?? string.Empty]);

            var versionsById = versions.ToDictionary(v => v.Id);

            // If requested version does not belong to this app -> fail
            if (!versionsById.ContainsKey(versionId))
                return MessageResult.FailureErrorNumberExtract(ErrorList._306);

            // 2) Load branch entries ONLY for productionBranchId (requirement)
            var versionIds = versionsById.Keys.ToHashSet();

            var branchEntriesRequest = await repoAppVersionBranch.GetWhereAsync(b =>
                b.BranchId == productionBranchId &&
                versionIds.Contains(b.AppVersionId));

            var branchEntries = branchEntriesRequest?.ToList() ?? [];

            // Find target entry for this version on this branch (might be missing)
            var target = branchEntries.FirstOrDefault(b => b.AppVersionId == versionId);

            var anyChange = false;

            if (isProduction)
            {
                // Ensure the target exists on this branch; if not, create it
                if (target == null)
                {
                    target = new AppVersionBranch
                    {
                        AddedAtUtc = DateTime.UtcNow,
                        AppVersionId = versionId,
                        BranchId = productionBranchId,
                        IsProductionOnThisBranch = true
                    };

                    await repoAppVersionBranch.AddOneAsync(target);
                    branchEntries.Add(target);
                    anyChange = true;
                }

                // Set only this version to Production on this branch; all others to false
                foreach (var entry in branchEntries)
                {
                    var shouldBeProd = entry.AppVersionId == versionId;
                    if (entry.IsProductionOnThisBranch != shouldBeProd)
                    {
                        entry.IsProductionOnThisBranch = shouldBeProd;
                        repoAppVersionBranch.Modify(entry);
                        anyChange = true;
                    }
                }
            }
            else
            {
                // isProduction == false:
                // Only meaningful if target exists and is currently production on this branch
                if (target == null)
                    return MessageResult.FailureErrorNumberExtract(ErrorList._306);

                if (!target.IsProductionOnThisBranch)
                    return MessageResult.FailureErrorNumberExtract(ErrorList._306);

                target.IsProductionOnThisBranch = false;
                repoAppVersionBranch.Modify(target);
                anyChange = true;

                // Pick "latest" other version on this same branch
                var last = branchEntries
                    .Where(x => x.AppVersionId != versionId)
                    .Select(x => new
                    {
                        Entry = x,
                        Version = versionsById.TryGetValue(x.AppVersionId, out var v) ? v : null
                    })
                    .Where(x => x.Version != null)
                    .OrderByDescending(x => x.Version!.Major)
                    .ThenByDescending(x => x.Version!.Minor)
                    .ThenByDescending(x => x.Version!.Patch)
                    .Select(x => x.Entry)
                    .FirstOrDefault();

                if (last == null)
                    return MessageResult.FailureErrorNumberExtract(ErrorList._306);

                if (!last.IsProductionOnThisBranch)
                {
                    last.IsProductionOnThisBranch = true;
                    repoAppVersionBranch.Modify(last);
                    anyChange = true;
                }
            }

            if (!anyChange)
                return MessageResult.FailureErrorNumberExtract(ErrorList._306);

            await databaseTransactionOperation.SaveAsync();
            return MessageResult.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Can't mark version to production one, version Id = {versionId}, api id = {apiId}",
                versionId, appId);

            return MessageResult.FailureErrorNumberExtract(ErrorList._306);
        }
    }


    public async Task<MessageResult<List<ApplicationDTO>>> GetOtherAppsUsingThisVersion(int versionId)
    {
        try
        {
            var appsCompatibilityWithThisVersion = await repoAppCompatibility.GetWhereAsync(x => x.TargetVersionId == versionId);

            var appsVersions = await repoAppVersion.GetWhereAsync(x =>
                appsCompatibilityWithThisVersion.Select(x => x.SourceVersionId).Contains(x.Id));

            var apps = appsVersions.Select(x => x.Application).Distinct().ToList().ConvertAll(x => Mappers.MapToDTO(x, -1));

            for (int i = 0; i < apps.Count; i++)
            {
                var versions = appsVersions.Where(x => x.ApplicationId == apps[i].Id).OrderByDescending(x => x.Id);
                var versionBranches = await repoAppVersionBranch.GetWhereAsync(b => versions.Select(x => x.Id).Contains(b.AppVersionId));
                if (versionBranches == null || !versionBranches.Any())
                    continue;

                var appVersions = versions.ToList().ConvertAll(x => Mappers.MapToDTO(x, false));

                foreach (var item in appVersions)
                {
                    item.IsProduction = versionBranches.FirstOrDefault(x => x.AppVersionId == item.Id)?.IsProductionOnThisBranch == true;
                }

                apps[i].Versions = appVersions;
            }

            return MessageResult<List<ApplicationDTO>>.Success(apps);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't get other applications using this version, version Id = {versionId}", versionId);
            return MessageResult<List<ApplicationDTO>>.FailureErrorNumberExtract(ErrorList._208);
        }
    }

    public async Task<MessageResult<List<DropDownItem>>> GetAllApplicationsNamesByBranchId(int branchId)
    {
        {
            try
            {
                var result = new List<DropDownItem>();

                var branch = await repoBranch.GetByIdAsync(branchId);

                var appsOfBranch = branch?.Applications.Select(x => x.ApplicationId);

                var applicationsDb = await repoApplication.GetAllSimpleByIds(appsOfBranch?.ToList() ?? []);

                foreach (var item in applicationsDb)
                {
                    result.Add(new DropDownItem()
                    {
                        Id = item.Id,
                        Value = item.Name
                    });
                }

                result = result.OrderBy(x => x.Value).ToList();

                return MessageResult<List<DropDownItem>>.Success(result);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Can't get all Applications Names");
                return MessageResult<List<DropDownItem>>.FailureErrorNumberExtract(ErrorList._207);
            }
        }
    }

    public async Task<MessageResult<List<BranchDto>>> GetBranchesOfAppVersion(int versionId)
    {
        try
        {
            var versions = await repoAppVersionBranch.GetWhereAsync(x => x.AppVersionId == versionId);
            var branches = versions.Where(a => a.Branch is not null).Select(x => x.Branch);
            return MessageResult<List<BranchDto>>.Success(branches.ToList().ConvertAll(BranchMappers.MapToDTO) ?? []);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't get all Applications Names");
            return MessageResult<List<BranchDto>>.FailureErrorNumberExtract(ErrorList._207);
        }
    }

    public async Task<MessageResult<List<ApplicationDTO>>> GetAppsNotAssignToShopId(int branchId)
    {

        try
        {
            var applicationsDb = await repoApplication.GetAllAsync();
            var applicationsBranchDb = await repoApplicationBranch.GetWhereAsync(x => x.BranchId == branchId);

            var branchAppIds = new HashSet<int>(applicationsBranchDb.Select(ab => ab.ApplicationId));

            var result = applicationsDb
                .Where(a => !branchAppIds.Contains(a.Id))
                .Select(a => Mappers.MapToDTO(a, -1))
                .ToList();

            return MessageResult<List<ApplicationDTO>>.Success(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't get all Applications");
            return MessageResult<List<ApplicationDTO>>.FailureErrorNumberExtract(ErrorList._206);
        }
    }

    public async Task<MessageResult<IList<ApplicationDTO>>> GetAllApplicationsForCompatibilities(int? excludeAppId = null)
    {
        try
        {
            var applicationsDb = await repoApplication.GetWhereAsync(x => x.Id != excludeAppId);

            List<ApplicationDTO> result = applicationsDb.ToList().ConvertAll(x => Mappers.MapToDTO(x, -1));

            var appsIds = applicationsDb.Select(x => x.Id);

            var versions = await repoAppVersion.GetWhereAsync(x => appsIds.Contains(x.ApplicationId));

            var versionsIds = versions.Select(a => a.Id);

            var appVersions = await repoAppVersionBranch.GetWhereAsync(x => versionsIds.Contains(x.AppVersionId) && appsIds.Contains(x.AppVersion.ApplicationId));

            var appVersionsNew = appVersions
                .GroupBy(x => x.BranchId)
                .Select(g => g.OrderByDescending(x => x.IsProductionOnThisBranch).First())
                .ToList();

            foreach (var item in result)
            {
                var version = appVersionsNew.Where(x => x.AppVersion.ApplicationId == item.Id);
                item.Versions = version.ToList().ConvertAll(Mappers.MapToDTO);
            }

            return MessageResult<IList<ApplicationDTO>>.Success(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't get all Applications For Compatibilities, excludeAppId = {Eid}", excludeAppId);
            return MessageResult<IList<ApplicationDTO>>.FailureErrorNumberExtract(ErrorList._206); // todo
        }
    }

    public async Task<MessageResult<IList<AppVersionDTO>>> GetAllApplicationsVersionsOfAppsIdsAndBranchId(List<int> appsIds, int branchId)
    {
        try
        {
            //var applicationsDb = await repoApplicationBranch.GetWhereAsync(x => appsIds.Contains(x.ApplicationId) && x.BranchId == branchId);

            var appVersions = await repoAppVersionBranch.GetWhereAsync(x => appsIds.Contains(x.AppVersion.ApplicationId) && x.BranchId == branchId);

            return MessageResult<IList<AppVersionDTO>>.Success(appVersions.ToList().ConvertAll(Mappers.MapToDTO));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't get all Applications For Compatibilities"); //todo
            return MessageResult<IList<AppVersionDTO>>.FailureErrorNumberExtract(ErrorList._206); // todo
        }
    }
}
