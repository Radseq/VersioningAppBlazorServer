using EFDataAccessLib.Models;

namespace EFDataAccessLib.Repos.Branches;

public interface IRepoApplicationBranch : IBasicRepoWrite<ApplicationBranch>, IBasicRepoRead<ApplicationBranch, int>
{
}
