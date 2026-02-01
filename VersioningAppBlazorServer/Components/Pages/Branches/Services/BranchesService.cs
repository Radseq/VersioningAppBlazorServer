using EFDataAccessLib.Repos;
using EFDataAccessLib.Repos.Branches;
using ReturnTypeWrapper;
using VersioningAppBlazorServer.Components.Pages.Branches.Models;
using VersioningAppBlazorServer.Components.Pages.Branches.Utils;
using VersioningAppBlazorServer.Models;
using VersioningAppBlazorServer.Models.UI;

namespace VersioningAppBlazorServer.Components.Pages.Branches.Services;

public class BranchesService : IBranchesService
{
    private readonly ILogger<BranchesService> logger;
    private readonly IRepoBranch repoBranch;
    private readonly IRepoApplicationBranch applicationBranch;
    private readonly IDatabaseTransactionOperation databaseTransactionOperation;

    public BranchesService(ILogger<BranchesService> _logger, IRepoBranch _repoBranch,
        IRepoApplicationBranch _applicationBranch,
        IDatabaseTransactionOperation _databaseTransactionOperation)
    {
        logger = _logger;
        repoBranch = _repoBranch;
        databaseTransactionOperation = _databaseTransactionOperation;
        applicationBranch = _applicationBranch;
    }

    public async Task<MessageResult<IList<BranchDto>>> GetAllBranches()
    {
        try
        {
            var branchesDb = await repoBranch.GetAllAsync();

            var result = branchesDb.ToList().ConvertAll(BranchMappers.MapToDTO);

            foreach (var item in branchesDb ?? [])
            {
                if (item.Children is not null && item.Children.Count > 0)
                {
                    var resultItem = result.FirstOrDefault(x => x.Id == item.Id);
                    if (resultItem is not null)
                    {
                        resultItem.Childrens = item.Children.ToList().ConvertAll(BranchMappers.MapToDTO);
                    }
                }
            }

            return MessageResult<IList<BranchDto>>.Success(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't get all branches");
            return MessageResult<IList<BranchDto>>.FailureErrorNumberExtract(ErrorList._2, "branches");
        }
    }

    public async Task<MessageResult<int>> AddNewBranch(BranchDto model)
    {
        try
        {
            var branchDb = await repoBranch.AddOneAsync(BranchMappers.MapToDB(model));
            await databaseTransactionOperation.SaveAsync();

            return MessageResult<int>.Success(branchDb.Id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't create branch");
            return MessageResult<int>.FailureErrorNumberExtract(ErrorList._3, "branch");
        }
    }

    public async Task<MessageResult<List<DropDownItem>>> GetAllBranchesNames()
    {
        try
        {
            var result = new List<DropDownItem>();

            var applicationsDb = await repoBranch.GetAllAsync();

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
            logger.LogError(ex, "Can't get all branches Names");
            return MessageResult<List<DropDownItem>>.FailureErrorNumberExtract(ErrorList._2, "branches for selector");
        }
    }

    public async Task<bool> IsAppAssignToBranchId(int branchId, int appId)
    {
        var appBranch = await applicationBranch.FirstOrDefaultAsync(x => x.BranchId == branchId && x.ApplicationId == appId);
        return appBranch != null;
    }

    public async Task<MessageResult> AssignAppsToBranchId(int branchId, List<int> appsIds)
    {
        try
        {
            var isAppsAlreadyInBranch = await applicationBranch.GetWhereAsync(x => x.BranchId == branchId && appsIds.Contains(x.ApplicationId));

            if (isAppsAlreadyInBranch.Count() > 0)
            {
                var names = string.Join(", ",
                    isAppsAlreadyInBranch
                        .Select(x => x.Application?.Name)
                        .Where(n => !string.IsNullOrWhiteSpace(n))
                        .Distinct()
                );
                return MessageResult.FailureErrorNumberExtract(ErrorList._501, names);
            }

            foreach (var item in appsIds)
            {
                await applicationBranch.AddOneAsync(new EFDataAccessLib.Models.ApplicationBranch()
                {
                    AddedAtUtc = DateTime.UtcNow,
                    ApplicationId = item,
                    BranchId = branchId,
                    IsEnabled = true
                });
            }

            await databaseTransactionOperation.SaveAsync();
            return MessageResult.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Can't Assign App To Branch!");
            return MessageResult.FailureErrorNumberExtract(ErrorList._502);
        }
    }
}
