using DeNoise.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DeNoise.Infrastructure.Persistence;

public sealed class EfUnitOfWork(DeNoiseDbContext db) : IUnitOfWork
{
    public Task CommitAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public async Task InTransactionAsync(Func<Task> work, CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction is not null)
        {
            await work();
            return;
        }
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await work();
        await tx.CommitAsync(ct);
    }

    public async Task InRetryableTransactionAsync(Func<Task> work, CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction is not null) throw new InvalidOperationException("A retryable transaction cannot join an outer transaction.");
        try
        {
            // Disposed (rolled back unless committed) before the catch runs.
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await work();
            await tx.CommitAsync(ct);
        }
        catch (Exception ex) when (Conflict(ex) is { } what)
        {
            db.ChangeTracker.Clear();
            throw new PersistenceConflictException(what, ex);
        }
    }

    private static string? Conflict(Exception ex) => ex switch
    {
        DbUpdateConcurrencyException => "row version changed concurrently",
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg } => $"unique constraint {pg.ConstraintName} violated concurrently",
        PostgresException { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected } pg => $"database conflict {pg.SqlState}",
        _ => null,
    };
}
