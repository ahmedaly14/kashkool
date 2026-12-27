using Kashkool.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Workspace> Workspaces { get; }
    DbSet<Group> Groups { get; }
    DbSet<Student> Students { get; }
    DbSet<Session> Sessions { get; }
    DbSet<Payment> Payments { get; }
    DbSet<AppUser> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Exam> Exams { get; }
    DbSet<Grade> Grades { get; }
    DbSet<MakeUp> MakeUps { get; }
    DbSet<ParentLink> ParentLinks { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
