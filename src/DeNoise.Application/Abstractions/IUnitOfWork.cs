namespace DeNoise.Application.Abstractions;

public interface IUnitOfWork
{
    Task CommitAsync(CancellationToken ct = default);

    /// <summary>Runs <paramref name="work"/> (which may commit several times) inside one database transaction; nested calls join the outer transaction.</summary>
    Task InTransactionAsync(Func<Task> work, CancellationToken ct = default);

    /// <summary>
    /// Runs <paramref name="work"/> in its own top-level transaction that the caller may retry. When a commit hits a
    /// concurrent write (a version check or a unique index), the transaction is rolled back, every tracked change is
    /// discarded and <see cref="PersistenceConflictException"/> is thrown, so a retry reads fresh rows. Cannot be nested.
    /// </summary>
    Task InRetryableTransactionAsync(Func<Task> work, CancellationToken ct = default);
}

/// <summary>A concurrent write won the race; see <see cref="IUnitOfWork.InRetryableTransactionAsync"/>.</summary>
public sealed class PersistenceConflictException(string message, Exception? inner = null) : Exception(message, inner);
