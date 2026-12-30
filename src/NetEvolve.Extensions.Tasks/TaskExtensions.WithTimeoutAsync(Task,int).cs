namespace NetEvolve.Extensions.Tasks;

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
    /// A timeout of <see cref="Timeout.Infinite"/> waits indefinitely and reports <see langword="true"/>.
    /// When the timeout elapses, <paramref name="task"/> is neither canceled nor observed any further.
    /// </remarks>
    /// <param name="task"><see cref="Task"/> to be accomplished.</param>
    /// <param name="timeoutInMilliseconds">The number of milliseconds to wait before there is a negative result.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see langword="true"/>, if <paramref name="task"/> completed before the timeout elapsed; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeoutInMilliseconds"/> is less than <see cref="Timeout.Infinite"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled before <paramref name="task"/> completed.</exception>
    public static async Task<bool> WithTimeoutAsync(
        this Task task,
        int timeoutInMilliseconds,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentOutOfRangeException.ThrowIfLessThan(timeoutInMilliseconds, Timeout.Infinite);

        cancellationToken.ThrowIfCancellationRequested();

        if (timeoutInMilliseconds <= 0)
        {
            await task.ConfigureAwait(false);
            return timeoutInMilliseconds == Timeout.Infinite;
        }

        if (task.IsCompleted)
        {
            // Surface the exception of a task that already failed or was canceled.
            await task.ConfigureAwait(false);
            return true;
        }

        var timeout = TimeSpan.FromMilliseconds(timeoutInMilliseconds);
#if NET8_0_OR_GREATER
        var wait = StartWaitAsync(task, timeout, TimeProvider.System, cancellationToken);
        await wait.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!IsCompletedInTime(wait, task, cancellationToken))
        {
            return false;
        }

        await task.ConfigureAwait(false);
        return true;
#else
        return await WaitWithTimeoutAsync(task, timeout, cancellationToken).ConfigureAwait(false);
#endif
    }
}
