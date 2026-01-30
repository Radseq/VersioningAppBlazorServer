using EFDataAccessLib.DataAccess;
using EFDataAccessLib.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace EFDataAccessLib.Repos.Branches;

public class RepoBranch : IRepoBranch
{
    private readonly ProgDbContext dataContext;

    public RepoBranch(ProgDbContext _dbContext)
    {
        dataContext = _dbContext;
    }

    public async Task<Branch> AddOneAsync(Branch entity)
    {
        await dataContext.Branch.AddAsync(entity);
        return entity;
    }

    public async Task<int> CountAsync()
    {
        return await dataContext.Branch.CountAsync();
    }

    public async Task<int> CountWhereAsync(Expression<Func<Branch, bool>> predicate)
    {
        return await dataContext.Branch.Where(predicate).CountAsync();
    }

    public async Task<Branch?> FirstOrDefaultAsync(Expression<Func<Branch, bool>> predicate)
    {
        return await dataContext.Branch.FirstOrDefaultAsync(predicate);
    }

    public async Task<IEnumerable<Branch>> GetAllAsync()
    {
        return await dataContext.Branch.Include(x => x.AppVersions).ToListAsync();
    }
    public async Task<Branch?> GetByIdAsync(int id)
    {
        return await dataContext.Branch.Include(a => a.Applications).Include(b => b.AppVersions).FirstOrDefaultAsync(x => x.Id == id);
    }
    public async Task<IEnumerable<Branch>> GetManyAsync(List<int> manyList)
    {
        return await dataContext.Branch.Where(i => manyList.Contains(i.Id)).ToListAsync();
    }

    public async Task<IEnumerable<Branch>> GetWhereAsync(Expression<Func<Branch, bool>> predicate)
    {
        return await dataContext.Branch.Where(predicate).ToListAsync();
    }

    public Branch Modify(Branch entity)
    {
        dataContext.Branch.Update(entity);
        return entity;
    }

    public void Remove(Branch entity)
    {
        dataContext.Branch.Remove(entity);
    }

    public void RemoveRange(IEnumerable<Branch> entities)
    {
        dataContext.Branch.RemoveRange(entities);
    }
}
