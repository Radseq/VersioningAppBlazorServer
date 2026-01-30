using EFDataAccessLib.Models;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace EFDataAccessLib.DataAccess;

public class ProgDbContext : DbContext
{
    public DbConnection DbConnection { get; set; }
    //public ProgDbContext() { }


    public ProgDbContext(DbContextOptions<ProgDbContext> options) : base(options)
    {
        if (Database.IsRelational())
        {
            DbConnection = Database.GetDbConnection();
        }
        //bool isExists = Database.EnsureCreated();
        //if (!isExists) Database.Migrate();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Application>()
            .HasIndex(a => a.Name)
            .IsUnique();

        modelBuilder.Entity<ApplicationBranch>(eb =>
        {
            eb.HasKey(x => new { x.ApplicationId, x.BranchId });

            eb.HasOne(x => x.Application)
              .WithMany(a => a.Branches)
              .HasForeignKey(x => x.ApplicationId);

            eb.HasOne(x => x.Branch)
              .WithMany(b => b.Applications)
              .HasForeignKey(x => x.BranchId);
        });

        modelBuilder.Entity<AppVersion>()
            .HasIndex(av => new { av.ApplicationId, av.Major, av.Minor, av.Patch })
            .IsUnique();

        modelBuilder.Entity<AppCompatibility>()
            .HasIndex(ac => new { ac.SourceVersionId, ac.TargetVersionId })
            .IsUnique();

        // Ensure AppVersion deletion cascades on Application delete
        modelBuilder.Entity<AppVersion>()
            .HasOne(av => av.Application)
            .WithMany(a => a.AppVersions)
            .HasForeignKey(av => av.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Explicitly define FK relationships for AppCompatibility
        modelBuilder.Entity<AppCompatibility>()
            .HasOne(ac => ac.SourceVersion)
            .WithMany(av => av.CompatibilitySourceVersions)
            .HasForeignKey(ac => ac.SourceVersionId)
            .OnDelete(DeleteBehavior.Restrict); // Prevent multiple cascade paths issue

        modelBuilder.Entity<AppCompatibility>()
            .HasOne(ac => ac.TargetVersion)
            .WithMany(av => av.CompatibilityTargetVersions)
            .HasForeignKey(ac => ac.TargetVersionId)
            .OnDelete(DeleteBehavior.Restrict); // Prevent multiple cascade paths issue


        modelBuilder.Entity<AppVersionBranch>(eb =>
        {
            // Join table key
            eb.HasKey(x => new { x.BranchId, x.AppVersionId });

            // "Version exists on branch"
            eb.HasOne(x => x.Branch)
              .WithMany(b => b.AppVersions)
              .HasForeignKey(x => x.BranchId)
              .OnDelete(DeleteBehavior.Cascade);

            eb.HasOne(x => x.AppVersion)
              .WithMany(v => v.Branches)
              .HasForeignKey(x => x.AppVersionId)
              .OnDelete(DeleteBehavior.Cascade);

            // Provenance: promoted-from (no inverse collection)
            eb.HasOne(x => x.PromotedFromBranch)
              .WithMany()
              .HasForeignKey(x => x.PromotedFromBranchId)
              .OnDelete(DeleteBehavior.Restrict);
        });
    }


    public DbSet<AppCompatibility> AppCompatibilities { get; set; }

    public DbSet<AppVersion> AppVersions { get; set; }

    public DbSet<Application> Applications { get; set; }

    public DbSet<Branch> Branch { get; set; }
    public DbSet<AppVersionBranch> AppVersionBranch { get; set; }
    public DbSet<ApplicationBranch> ApplicationBranch { get; set; }
}
