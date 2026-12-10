namespace AskAI.Infrastructure.Shared.Ai;

/// <summary>
/// The 4 GB GPU runs one heavy AI task at a time (BC-05). Uploads, searches and answers all go through this lock,
/// so they never overlap.
/// </summary>
public sealed class GpuLock : IDisposable
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    /// <summary>Runs the work when the GPU is free, waiting as long as needed (uploads).</summary>
    public async Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            return await work();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>Runs the work when the GPU is free; throws <see cref="GpuBusyException"/> if it stays busy longer than <paramref name="maxWait"/> (chat).</summary>
    public async Task<T> RunAsync<T>(Func<Task<T>> work, TimeSpan maxWait, CancellationToken cancellationToken)
    {
        var acquired = await _semaphore.WaitAsync(maxWait, cancellationToken);
        if (!acquired)
        {
            throw new GpuBusyException();
        }

        try
        {
            return await work();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public void Dispose()
    {
        _semaphore.Dispose();
    }
}

/// <summary>The GPU stayed busy (for example with an upload) longer than the caller wanted to wait.</summary>
public sealed class GpuBusyException() : Exception("The GPU is busy with another AI task.");
