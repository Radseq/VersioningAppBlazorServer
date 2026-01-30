using EFDataAccessLib.DataAccess;
using EFDataAccessLib.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace EFDataAccessLib.Repos.Branches;

public class RepoAppVersionBranch : IRepoAppVersionBranch
{
    private readonly ProgDbContext dataContext;

    public RepoAppVersionBranch(ProgDbContext _dbContext)
    {
        dataContext = _dbContext;
    }

    public async Task<AppVersionBranch> AddOneAsync(AppVersionBranch entity)
    {
        await dataContext.AppVersionBranch.AddAsync(entity);
        return entity;
    }

    public async Task<int> CountAsync()
    {
        return await dataContext.AppVersionBranch.CountAsync();
    }

    public async Task<int> CountWhereAsync(Expression<Func<AppVersionBranch, bool>> predicate)
    {
        return await dataContext.AppVersionBranch.Where(predicate).CountAsync();
    }

    public async Task<AppVersionBranch?> FirstOrDefaultAsync(Expression<Func<AppVersionBranch, bool>> predicate)
    {
        return await dataContext.AppVersionBranch.FirstOrDefaultAsync(predicate);
    }

    public async Task<IEnumerable<AppVersionBranch>> GetAllAsync()
    {
        return await dataContext.AppVersionBranch.Include(x => x.AppVersion).ToListAsync();
    }
    public async Task<AppVersionBranch?> GetByIdAsync(int id)
    {
        throw new NotImplementedException();
    }
    public async Task<IEnumerable<AppVersionBranch>> GetManyAsync(List<int> manyList)
    {
        throw new NotImplementedException();
    }

    public async Task<IEnumerable<AppVersionBranch>> GetWhereAsync(Expression<Func<AppVersionBranch, bool>> predicate)
    {
        return await dataContext.AppVersionBranch.Include(a => a.AppVersion).Where(predicate).ToListAsync();
    }

    public AppVersionBranch Modify(AppVersionBranch entity)
    {
        dataContext.AppVersionBranch.Update(entity);
        return entity;
    }

    public void Remove(AppVersionBranch entity)
    {
        dataContext.AppVersionBranch.Remove(entity);
    }

    public void RemoveRange(IEnumerable<AppVersionBranch> entities)
    {
        dataContext.AppVersionBranch.RemoveRange(entities);
    }
}
