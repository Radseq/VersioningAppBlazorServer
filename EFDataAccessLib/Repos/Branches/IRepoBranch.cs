using EFDataAccessLib.Models;

namespace EFDataAccessLib.Repos.Branches;

public interface IRepoBranch : IBasicRepoWrite<Branch>, IBasicRepoRead<Branch, int>
{
}
