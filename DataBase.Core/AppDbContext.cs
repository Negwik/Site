using AdmissionApp.Models;
using Microsoft.EntityFrameworkCore;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Applicant> Applicants => Set<Applicant>();
    public DbSet<Application> Applications => Set<Application>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Автоматический расчёт среднего балла при сохранении
        modelBuilder.Entity<Applicant>()
            .Property(a => a.AvgScore)
            .HasComputedColumnSql("CAST((Grade1 + Grade2 + Grade3 + Grade4 + Grade5) AS DECIMAL(5,2)) / 5");


        base.OnModelCreating(modelBuilder);
    }
}