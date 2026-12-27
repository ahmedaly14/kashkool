using Kashkool.Application.Abstractions;
using Kashkool.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<MakeUp> MakeUps => Set<MakeUp>();
    public DbSet<ParentLink> ParentLinks => Set<ParentLink>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Workspace>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(80).IsRequired();
        });

        modelBuilder.Entity<Group>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(Group.MaxNameLength).IsRequired();
            e.Property(x => x.DaysCsv).HasMaxLength(120).IsRequired();
            e.HasIndex(x => new { x.WorkspaceId, x.IsActive });
            e.Ignore(x => x.Days);
        });

        modelBuilder.Entity<Exam>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(80).IsRequired();
            e.Property(x => x.MaxScore).HasPrecision(10, 2);
            e.HasIndex(x => new { x.WorkspaceId, x.GroupId, x.Date });
        });

        modelBuilder.Entity<Grade>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Score).HasPrecision(10, 2);
            e.HasIndex(x => new { x.ExamId, x.StudentId }).IsUnique();
        });

        modelBuilder.Entity<MakeUp>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Note).HasMaxLength(200);
            e.HasIndex(x => new { x.WorkspaceId, x.StudentId });
        });

        modelBuilder.Entity<ParentLink>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Token).HasMaxLength(120).IsRequired();
            e.HasIndex(x => x.Token).IsUnique();
            e.HasIndex(x => x.StudentId);
        });

        modelBuilder.Entity<Student>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(Student.MaxNameLength).IsRequired();
            e.Property(x => x.ParentPhone).HasMaxLength(20);
            e.Property(x => x.MonthlyFee).HasPrecision(10, 2);
            e.HasIndex(x => new { x.WorkspaceId, x.IsActive });
        });

        modelBuilder.Entity<Session>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.WorkspaceId, x.GroupId, x.Date }).IsUnique();
            e.HasMany(x => x.Attendance)
                .WithOne()
                .HasForeignKey(a => a.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.Attendance).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Attendance>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.SessionId, x.StudentId }).IsUnique();
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Amount).HasPrecision(10, 2);
            e.HasIndex(x => new { x.StudentId, x.Year, x.Month });
        });

        modelBuilder.Entity<AppUser>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.PasswordHash).IsRequired();
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Token).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Token).IsUnique();
        });
    }
}
