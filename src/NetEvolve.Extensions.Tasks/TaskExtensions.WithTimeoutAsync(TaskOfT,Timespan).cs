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
    /// Waits for the supplied <see cref="Task{TResult}"/> to complete, but no longer than the specified timeout.
    /// </summary>
    /// <remarks>
    /// A timeout of zero waits for <paramref name="task"/> to complete and reports <see langword="false"/>.
    /// A timeout of <see cref="Timeout.InfiniteTimeSpan"/> waits indefinitely and reports <see langword="true"/>.
    /// When the timeout elapses, <paramref name="task"/> is not canceled. The method still waits for its result and reports <see langword="false"/>.
    /// </remarks>
    /// <typeparam name="T">The type of the result produced by <paramref name="task"/>.</typeparam>
    /// <param name="task"><see cref="Task{TResult}"/> to be accomplished.</param>
    /// <param name="timeout">The time span to wait before the result is <see langword="false"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A tuple with <c>completedInTime</c> and <c>result</c>. <c>completedInTime</c> is <see langword="true"/> and <c>result</c> is the result of
    /// <paramref name="task"/>, if it completed before the timeout elapsed; otherwise <c>completedInTime</c> is <see langword="false"/>
    /// and <c>result</c> is still the result of <paramref name="task"/>, returned once it completed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is less than <see cref="Timeout.InfiniteTimeSpan"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled before <paramref name="task"/> completed.</exception>
    public static async Task<(bool completedInTime, T result)> WithTimeoutAsync<T>(
        this Task<T> task,
        TimeSpan timeout,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentOutOfRangeException.ThrowIfLessThan(timeout, Timeout.InfiniteTimeSpan);

        cancellationToken.ThrowIfCancellationRequested();

        if (timeout <= TimeSpan.Zero)
        {
            return (timeout == Timeout.InfiniteTimeSpan, await task.ConfigureAwait(false));
        }

        if (task.IsCompleted)
        {
            return (true, await task.ConfigureAwait(false));
        }

#if NET8_0_OR_GREATER
        var wait = StartWaitAsync(task, timeout, TimeProvider.System, cancellationToken);
        await wait.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        var completedInTime = IsCompletedInTime(wait, task, cancellationToken);
        if (completedInTime)
        {
            await ResumeOnThreadPool();
        }
#else
        var completedInTime = await WaitWithTimeoutAsync(task, timeout, cancellationToken).ConfigureAwait(false);
#endif

        // The result is always delivered, even after the timeout elapsed. completedInTime only reports whether it arrived in time.
        return (completedInTime, await task.ConfigureAwait(false));
    }

#if NET8_0_OR_GREATER
    /// <summary>
    /// Waits for the supplied <see cref="Task{TResult}"/> to complete, but no longer than the specified timeout, measured by <paramref name="timeProvider"/>.
    /// </summary>
    /// <remarks>
    /// A timeout of zero waits for <paramref name="task"/> to complete and reports <see langword="false"/>.
    /// A timeout of <see cref="Timeout.InfiniteTimeSpan"/> waits indefinitely and reports <see langword="true"/>.
    /// When the timeout elapses, <paramref name="task"/> is not canceled. The method still waits for its result and reports <see langword="false"/>.
    /// </remarks>
    /// <typeparam name="T">The type of the result produced by <paramref name="task"/>.</typeparam>
    /// <param name="task"><see cref="Task{TResult}"/> to be accomplished.</param>
    /// <param name="timeout">The time span to wait before the result is <see langword="false"/>.</param>
    /// <param name="timeProvider">The <see cref="TimeProvider"/> with which to interpret <paramref name="timeout"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A tuple with <c>completedInTime</c> and <c>result</c>. <c>completedInTime</c> is <see langword="true"/> and <c>result</c> is the result of
    /// <paramref name="task"/>, if it completed before the timeout elapsed; otherwise <c>completedInTime</c> is <see langword="false"/>
    /// and <c>result</c> is still the result of <paramref name="task"/>, returned once it completed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="timeProvider"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is less than <see cref="Timeout.InfiniteTimeSpan"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled before <paramref name="task"/> completed.</exception>
    public static async Task<(bool completedInTime, T result)> WithTimeoutAsync<T>(
        this Task<T> task,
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
            return (timeout == Timeout.InfiniteTimeSpan, await task.ConfigureAwait(false));
        }

        if (task.IsCompleted)
        {
            return (true, await task.ConfigureAwait(false));
        }

        var wait = StartWaitAsync(task, timeout, timeProvider, cancellationToken);
        await wait.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        var completedInTime = IsCompletedInTime(wait, task, cancellationToken);
        if (completedInTime)
        {
            await ResumeOnThreadPool();
        }

        // The result is always delivered, even after the timeout elapsed. completedInTime only reports whether it arrived in time.
        return (completedInTime, await task.ConfigureAwait(false));
    }
#endif
}
