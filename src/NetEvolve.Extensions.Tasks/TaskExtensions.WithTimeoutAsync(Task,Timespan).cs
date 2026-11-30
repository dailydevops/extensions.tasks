namespace NetEvolve.Extensions.Tasks;

using System;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Extension methods for <see cref="Task"/>, <see cref="Task{TResult}" />, <see cref="ValueTask"/> and <see cref="ValueTask{TResult}"/>.
/// </summary>
public static partial class TaskExtensions
{
    /// <summary>
    /// Waits for the supplied <see cref="Task"/> to complete, but no longer than the specified timeout.
    /// </summary>
    /// <remarks>
    /// A timeout of zero waits for <paramref name="task"/> to complete and reports <see langword="false"/>.
    /// A timeout of <see cref="Timeout.InfiniteTimeSpan"/> waits indefinitely and reports <see langword="true"/>.
    /// When the timeout elapses, <paramref name="task"/> is neither canceled nor observed any further.
    /// </remarks>
    /// <param name="task"><see cref="Task"/> to be accomplished.</param>
    /// <param name="timeout">The time span to wait before the result is <see langword="false"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see langword="true"/>, if <paramref name="task"/> completed before the timeout elapsed; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is less than <see cref="Timeout.InfiniteTimeSpan"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled before <paramref name="task"/> completed.</exception>
    public static async Task<bool> WithTimeoutAsync(
        this Task task,
        TimeSpan timeout,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentOutOfRangeException.ThrowIfLessThan(timeout, Timeout.InfiniteTimeSpan);

        cancellationToken.ThrowIfCancellationRequested();

        if (timeout <= TimeSpan.Zero)
        {
            await task.ConfigureAwait(false);
            return timeout == Timeout.InfiniteTimeSpan;
        }

        if (task.IsCompleted)
        {
            return true;
        }

#if NET8_0_OR_GREATER
        var wait = StartWaitAsync(task, timeout, TimeProvider.System, cancellationToken);
        await wait.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!IsCompletedInTime(wait, task, cancellationToken))
        {
            return false;
        }

        await ResumeOnThreadPool();
        await task.ConfigureAwait(false);
        return true;
#else
        return await WaitWithTimeoutAsync(task, timeout, cancellationToken).ConfigureAwait(false);
#endif
    }

#if NET8_0_OR_GREATER
    /// <summary>
    /// Waits for the supplied <see cref="Task"/> to complete, but no longer than the specified timeout, measured by <paramref name="timeProvider"/>.
    /// </summary>
    /// <remarks>
    /// A timeout of zero waits for <paramref name="task"/> to complete and reports <see langword="false"/>.
    /// A timeout of <see cref="Timeout.InfiniteTimeSpan"/> waits indefinitely and reports <see langword="true"/>.
    /// When the timeout elapses, <paramref name="task"/> is neither canceled nor observed any further.
    /// </remarks>
    /// <param name="task"><see cref="Task"/> to be accomplished.</param>
    /// <param name="timeout">The time span to wait before the result is <see langword="false"/>.</param>
    /// <param name="timeProvider">The <see cref="TimeProvider"/> with which to interpret <paramref name="timeout"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see langword="true"/>, if <paramref name="task"/> completed before the timeout elapsed; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="timeProvider"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is less than <see cref="Timeout.InfiniteTimeSpan"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled before <paramref name="task"/> completed.</exception>
    public static async Task<bool> WithTimeoutAsync(
        this Task task,
        TimeSpan timeout,
        TimeProvider timeProvider,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentOutOfRangeException.ThrowIfLessThan(timeout, Timeout.InfiniteTimeSpan);
        ArgumentNullException.ThrowIfNull(timeProvider);

        cancellationToken.ThrowIfCancellationRequested();

        if (timeout <= TimeSpan.Zero)
        {
            await task.ConfigureAwait(false);
            return timeout == Timeout.InfiniteTimeSpan;
        }

        if (task.IsCompleted)
        {
            return true;
        }

        var wait = StartWaitAsync(task, timeout, timeProvider, cancellationToken);
        await wait.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!IsCompletedInTime(wait, task, cancellationToken))
        {
            return false;
        }

        await ResumeOnThreadPool();
        await task.ConfigureAwait(false);
        return true;
    }

    // The wait is split into two synchronous helpers, so every public overload awaits it in its own async frame
    // instead of going through a second async method.
    private static Task StartWaitAsync(
        Task task,
        TimeSpan timeout,
        TimeProvider timeProvider,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Same limit and parameter name as the Task.Delay based implementation of the older target frameworks.
        if ((long)timeout.TotalMilliseconds > 0xFFFFFFFE)
        {
#pragma warning disable CA2208, MA0015 // "delay" is what the older target frameworks report.
            throw new ArgumentOutOfRangeException("delay");
#pragma warning restore CA2208, MA0015
        }

        // Awaited with SuppressThrowing: no throw on timeout or cancellation, the outcome is read by IsCompletedInTime.
        return task.WaitAsync(timeout, timeProvider, cancellationToken);
    }

    // On completion in time the caller resumes on the thread pool and never inline on the thread that completed the task.
    private static System.Runtime.CompilerServices.ConfiguredTaskAwaitable ResumeOnThreadPool() =>
        Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);

#pragma warning disable NE0009 // The outcome of the wait decides first; the token is only checked if the task did not complete first.
    private static bool IsCompletedInTime(Task wait, Task task, CancellationToken cancellationToken)
    {
        if (HasTaskCompletedFirst(wait, task, cancellationToken))
        {
            return true;
        }

        // Surface the caller's token as OperationCanceledException, not the TaskCanceledException of WaitAsync.
        cancellationToken.ThrowIfCancellationRequested();
        return false;
    }

    // WaitAsync records whichever happened first: completion of the task, the timeout or the caller's cancellation.
    // Reading that outcome, and not the state of the task afterwards, keeps the first-wins behavior of Task.WhenAny.
    private static bool HasTaskCompletedFirst(Task wait, Task task, CancellationToken cancellationToken)
    {
        if (wait.IsCompletedSuccessfully)
        {
            return true;
        }

        if (wait.IsFaulted)
        {
            // Faulted by the timeout with a TimeoutException of WaitAsync, or by the task with the task's own exceptions.
            // The task may itself fault with a TimeoutException, so only the reference tells them apart.
            return wait.Exception!.InnerException is not TimeoutException timeoutException
                || (task.IsFaulted && ReferenceEquals(task.Exception!.InnerException, timeoutException));
        }

        // Canceled by the task itself or by the caller's token.
        if (!task.IsCanceled)
        {
            return false;
        }

        if (!cancellationToken.IsCancellationRequested)
        {
            return true;
        }

        // Both are canceled: the token recorded by WaitAsync tells which one came first.
        try
        {
#pragma warning disable VSTHRD002 // The wait is already completed.
            wait.GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
            return true;
        }
        catch (OperationCanceledException ex)
        {
            return ex.CancellationToken != cancellationToken;
        }
    }
#pragma warning restore NE0009
#else
    private static async Task<bool> WaitWithTimeoutAsync(
        Task task,
        TimeSpan timeout,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var winner = await Task.WhenAny(task, Task.Delay(timeout, cts.Token)).ConfigureAwait(false);
        if (winner == task)
        {
            cts.Cancel();
        }
        else
        {
            // Surface the caller's token, not the internal linked one.
            cancellationToken.ThrowIfCancellationRequested();
        }

        await winner.ConfigureAwait(false);
        return winner == task;
    }
#endif
}
