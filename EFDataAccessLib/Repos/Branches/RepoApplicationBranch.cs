using EFDataAccessLib.DataAccess;
using EFDataAccessLib.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace EFDataAccessLib.Repos.Branches;

public class RepoApplicationBranch : IRepoApplicationBranch
{
    private readonly ProgDbContext dataContext;

    public RepoApplicationBranch(ProgDbContext _dbContext)
    {
        dataContext = _dbContext;
    }

    public async Task<ApplicationBranch> AddOneAsync(ApplicationBranch entity)
    {
        await dataContext.ApplicationBranch.AddAsync(entity);
        return entity;
    }

    public async Task<int> CountAsync()
    {
        return await dataContext.ApplicationBranch.CountAsync();
    }

    public async Task<int> CountWhereAsync(Expression<Func<ApplicationBranch, bool>> predicate)
    {
        return await dataContext.ApplicationBranch.Where(predicate).CountAsync();
    }

    public async Task<ApplicationBranch?> FirstOrDefaultAsync(Expression<Func<ApplicationBranch, bool>> predicate)
    {
        return await dataContext.ApplicationBranch.FirstOrDefaultAsync(predicate);
    }

    public async Task<IEnumerable<ApplicationBranch>> GetAllAsync()
    {
        return await dataContext.ApplicationBranch.Include(x => x.Application).ToListAsync();
    }
    public async Task<ApplicationBranch?> GetByIdAsync(int id)
    {
        throw new NotImplementedException();
    }
    public async Task<IEnumerable<ApplicationBranch>> GetManyAsync(List<int> manyList)
    {
        throw new NotImplementedException();
    }

    public async Task<IEnumerable<ApplicationBranch>> GetWhereAsync(Expression<Func<ApplicationBranch, bool>> predicate)
    {
        return await dataContext.ApplicationBranch.Include(x => x.Application).Where(predicate).ToListAsync();
    }

    public ApplicationBranch Modify(ApplicationBranch entity)
    {
        dataContext.ApplicationBranch.Update(entity);
        return entity;
    }

    public void Remove(ApplicationBranch entity)
    {
        dataContext.ApplicationBranch.Remove(entity);
    }

    public void RemoveRange(IEnumerable<ApplicationBranch> entities)
    {
        dataContext.ApplicationBranch.RemoveRange(entities);
    }
}
