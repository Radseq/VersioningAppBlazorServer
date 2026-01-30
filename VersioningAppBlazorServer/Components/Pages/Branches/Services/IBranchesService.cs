using ReturnTypeWrapper;
using VersioningAppBlazorServer.Components.Pages.Branches.Models;
using VersioningAppBlazorServer.Models;
using VersioningAppBlazorServer.Models.UI;

namespace VersioningAppBlazorServer.Components.Pages.Branches.Services;

public interface IBranchesService
{
    Task<MessageResult<IList<BranchDto>>> GetAllBranches();
    Task<MessageResult<int>> AddNewBranch(BranchDto model);
    Task<MessageResult<List<DropDownItem>>> GetAllBranchesNames();
    Task<bool> IsAppAssignToBranchId(int branchId, int appId);
    Task<MessageResult> AssignAppsToBranchId(int branchId, List<int> appId);
}
