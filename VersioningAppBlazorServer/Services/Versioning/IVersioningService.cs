using VersioningAppBlazorServer.Models;
using VersioningAppBlazorServer.Models.UI;
using ReturnTypeWrapper;
using VersioningAppBlazorServer.Components.Pages.Branches.Models;

namespace VersioningAppBlazorServer.Services.Versioning;

public interface IVersioningService
{
    Task<MessageResult<KeyValuePair<int, int>>> AddNewApplication(ApplicationDTO application);
    Task<MessageResult<int>> AddNewVersion(AppVersionDTO appVersion,
        bool doInheritCompatibilityOfPreviousVersions, bool updateThisVersionToAllOtherAppsUsingPreviousVersion, int productionBranchId);
    Task<MessageResult> AddNewVersionCompatibilities(int versionId, List<AppCompatibilityDTO> compatibilities);
    Task<MessageResult<ApplicationDTO>> GetApplicationById(int id);
    Task<MessageResult<List<DropDownItem>>> GetAllApplicationsNames();
    Task<MessageResult<List<DropDownItem>>> GetAllApplicationsNamesByBranchId(int branchId);
    Task<MessageResult<List<KeyValuePair<int, string>>>> GetSelectedAppVersions(int appId);
    Task<MessageResult<IList<ApplicationDTO>>> GetCompatibilityApplications(int appVersionId);
    Task<MessageResult<AppVersionDTO>> GetAppVersion(int appVersionId);
    Task<MessageResult<IList<ApplicationDTO>>> GetAllApplications();
    Task<MessageResult<IList<AppCompatibilityDTO>>> GetVersionCompatibilities(int appVersionId);
    Task<MessageResult> DeleteAppCompatibility(int appVersionId, int appVersionIdToDelete);
    Task<MessageResult> DeleteApplication(int appId);
    Task<MessageResult> DeleteApplicationVersion(int appVersionId);
    Task<MessageResult> UpgradeApplicationVersionCompatibility(int appId, int sourceAppVersionId, int oldVersionId, int newVersionId);
    Task<MessageResult> DowngradeApplicationVersionCompatibility(int appId, int oldVersionId, int newVersionId);
    Task<MessageResult<IList<ViewChangelog>>> LoadLastChangelogs(int appId, int versionId);
    Task<MessageResult> SetVersionToProduction(int appId, int versionId, bool isProduction, int productionBranchId);
    Task<MessageResult<List<ApplicationDTO>>> GetOtherAppsUsingThisVersion(int versionId);
    Task<MessageResult<List<BranchDto>>> GetBranchesOfAppVersion(int versionId);
    Task<MessageResult<IList<ApplicationDTO>>> GetAllApplicationsOfBranch(int branchId, int? excludeAppId = null);
    Task<MessageResult<List<ApplicationDTO>>> GetAppsNotAssignToBranchId(int branchId);
    Task<MessageResult<IList<ApplicationDTO>>> GetAllApplicationsForCompatibilities(int? excludeAppId = null);
    Task<MessageResult<IList<AppVersionDTO>>> GetAllApplicationsVersionsOfAppsIdsAndBranchId(List<int> appsIds, int branchId);
}
