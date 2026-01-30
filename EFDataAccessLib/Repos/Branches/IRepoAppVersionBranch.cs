using EFDataAccessLib.Models;

namespace EFDataAccessLib.Repos.Branches;

public interface IRepoAppVersionBranch : IBasicRepoWrite<AppVersionBranch>, IBasicRepoRead<AppVersionBranch, int>
{
}
