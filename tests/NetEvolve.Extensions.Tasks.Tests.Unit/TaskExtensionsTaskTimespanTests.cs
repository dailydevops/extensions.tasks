namespace NetEvolve.Extensions.Tasks.Tests.Unit;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;

[UnitTest]
[ExcludeFromCodeCoverage]
public class TaskExtensionsTaskTimespanTests
{
    [Test]
    public async Task WithTimeoutAsync_ParamTaskNull_ArgumentNullException()
    {
        Task task = null!;

        var testCode = async () => await task.WithTimeoutAsync(TimeSpan.FromMilliseconds(100)).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<ArgumentNullException>("task", testCode);
    }

    [Test]
    public async Task WithTimeoutAsync_CompletedInTimeTrue_Expected(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeout = TimeSpan.FromMilliseconds(1000);

        var completedInTime = await TestMethod(cancellationToken)
            .WithTimeoutAsync(timeout, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsTrue();

        static async Task TestMethod(CancellationToken token = default) =>
            await Task.Delay(20, cancellationToken: token).ConfigureAwait(false);
    }

    [Test]
    public async Task WithTimeoutAsync_CompletedInTimeFalse_Expected(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeout = TimeSpan.FromMilliseconds(20);
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var completedInTime = await pending
            .Task.WithTimeoutAsync(timeout, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsFalse();
    }

    [Test]
    public async Task WithTimeoutAsync_CanceledWhileWaiting_ThrowsOperationCanceledException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeout = TimeSpan.FromMinutes(1);
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var waiting = pending.Task.WithTimeoutAsync(timeout, cts.Token);
#if NET8_0_OR_GREATER
        await cts.CancelAsync().ConfigureAwait(false);
#else
        cts.Cancel();
#endif

        var testCode = async () => await waiting.ConfigureAwait(false);
        var exception = await Assert.ThrowsAsync<OperationCanceledException>(testCode);
        _ = await Assert.That(exception!.CancellationToken).IsEqualTo(cts.Token);
    }

    [Test]
    public async Task WithTimeoutAsync_TaskAlreadyCompleted_Expected(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeout = TimeSpan.FromMilliseconds(100);

        var completedInTime = await TestMethod()
            .WithTimeoutAsync(timeout, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsTrue();

        static Task TestMethod() => Task.CompletedTask;
    }

    [Test]
    public async Task WithTimeoutAsync_TimeoutZeroTaskAlreadyCompleted_ReturnsFalse(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeout = TimeSpan.Zero;

        var completedInTime = await TestMethod()
            .WithTimeoutAsync(timeout, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsFalse();

        static Task TestMethod() => Task.CompletedTask;
    }

    [Test]
    public async Task WithTimeoutAsync_TimeoutInfinite_Expected(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeout = Timeout.InfiniteTimeSpan;

        var completedInTime = await TestMethod(cancellationToken)
            .WithTimeoutAsync(timeout, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsTrue();

        static async Task TestMethod(CancellationToken token = default) =>
            await Task.Delay(1000, cancellationToken: token).ConfigureAwait(false);
    }

    [Test]
    public async Task WithTimeoutAsync_TimeoutZero_Expected(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeout = TimeSpan.Zero;

        var completedInTime = await TestMethod(cancellationToken)
            .WithTimeoutAsync(timeout, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsFalse();

        static async Task TestMethod(CancellationToken token = default) =>
            await Task.Delay(1000, cancellationToken: token).ConfigureAwait(false);
    }

    [Test]
    public async Task WithTimeoutAsync_TimeoutMinusTwo_ThrowArgumentOutOfRangeException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeout = new TimeSpan(0, 0, 0, 0, -2);

        var testCode = async () =>
            await TestMethod(cancellationToken)
                .WithTimeoutAsync(timeout, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<ArgumentOutOfRangeException>("timeout", testCode);

        static async Task TestMethod(CancellationToken token = default) =>
            await Task.Delay(1000, cancellationToken: token).ConfigureAwait(false);
    }

    [Test]
    public async Task WithTimeoutAsync_TaskFaultsBeforeTimeout_ThrowsException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var testCode = async () =>
            await TestMethod(cancellationToken)
                .WithTimeoutAsync(TimeSpan.FromMilliseconds(1000), cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(testCode);

        static async Task TestMethod(CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();

            await Task.Delay(20, cancellationToken: token).ConfigureAwait(false);
            throw new InvalidOperationException();
        }
    }

    [Test]
    public async Task WithTimeoutAsync_TimeoutInfiniteTaskFaults_ThrowsException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var testCode = async () =>
            await TestMethod(cancellationToken)
                .WithTimeoutAsync(Timeout.InfiniteTimeSpan, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(testCode);

        static async Task TestMethod(CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();

            await Task.Delay(20, cancellationToken: token).ConfigureAwait(false);
            throw new InvalidOperationException();
        }
    }

    [Test]
    public async Task WithTimeoutAsync_CanceledWhileWaiting_ThrowsExactOperationCanceledException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var waiting = pending.Task.WithTimeoutAsync(TimeSpan.FromMinutes(1), cts.Token);
        cts.CancelAfter(20);

        var testCode = async () => await waiting.ConfigureAwait(false);
        var exception = await Assert.ThrowsAsync<OperationCanceledException>(testCode);

        // Not a derived TaskCanceledException.
        _ = await Assert.That(exception!.GetType()).IsEqualTo(typeof(OperationCanceledException));
    }

    [Test]
    public async Task WithTimeoutAsync_TaskCanceledWhileWaiting_ThrowsTaskCanceledException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiting = pending.Task.WithTimeoutAsync(TimeSpan.FromMinutes(1), cancellationToken);
        pending.SetCanceled(CancellationToken.None);

        // The task itself was canceled, not the caller's token: its own exception surfaces.
        var testCode = async () => await waiting.ConfigureAwait(false);
        var exception = await Assert.ThrowsAsync<OperationCanceledException>(testCode);
        _ = await Assert.That(exception!.GetType()).IsEqualTo(typeof(TaskCanceledException));
    }

    [Test]
    public async Task WithTimeoutAsync_CompletedInTime_ResumesOnExpectedThread(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Continuations may run inline on the completing thread, so the thread of the caller's continuation is observable.
        var pending = new TaskCompletionSource();
        using var release = new ManualResetEventSlim();
        var resumedOnThread = 0;
        var completingThread = 0;

        async Task ObserveAsync()
        {
            _ = await pending.Task.WithTimeoutAsync(TimeSpan.FromMinutes(1), cancellationToken).ConfigureAwait(false);
            resumedOnThread = Environment.CurrentManagedThreadId;
        }

        var observing = ObserveAsync();

        // The completing thread stays alive until the assertion, so its managed thread id is not reused.
        var thread = new Thread(() =>
        {
            completingThread = Environment.CurrentManagedThreadId;
            pending.SetResult();
            release.Wait(TimeSpan.FromSeconds(30));
        })
        {
            IsBackground = true,
        };
        thread.Start();

        await observing.ConfigureAwait(false);
        var sameThread = resumedOnThread == completingThread;
        release.Set();

#if NET8_0_OR_GREATER
        // .NET 8 and newer resume the caller on the thread pool.
        _ = await Assert.That(sameThread).IsFalse();
#else
        // Older target frameworks resume the caller inline on the completing thread.
        _ = await Assert.That(sameThread).IsTrue();
#endif
    }

    [Test]
    public async Task WithTimeoutAsync_TaskAlreadyFaulted_ReturnsTrue(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var faulted = Task.FromException(new InvalidOperationException());

        var completedInTime = await faulted
            .WithTimeoutAsync(TimeSpan.FromMilliseconds(100), cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsTrue();
    }

    [Test]
    public async Task WithTimeoutAsync_TaskFaultsWithTimeoutException_ThrowsSameException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new TimeoutException("source");
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiting = pending.Task.WithTimeoutAsync(TimeSpan.FromMinutes(1), cancellationToken);
        pending.SetException(expected);

        var testCode = async () => await waiting.ConfigureAwait(false);
        var exception = await Assert.ThrowsAsync<TimeoutException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WithTimeoutAsync_TimeoutElapsedThenTaskFaults_ReturnsFalse(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var completedInTime = await pending
            .Task.WithTimeoutAsync(TimeSpan.FromMilliseconds(20), cancellationToken)
            .ConfigureAwait(false);
        pending.SetException(new InvalidOperationException());

        _ = await Assert.That(completedInTime).IsFalse();
    }

    [Test]
    public async Task WithTimeoutAsync_TimeoutZero_WaitsForCompletion(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiting = pending.Task.WithTimeoutAsync(TimeSpan.Zero, cancellationToken);
        await Task.Delay(50, cancellationToken).ConfigureAwait(false);
        _ = await Assert.That(waiting.IsCompleted).IsFalse();

        pending.SetResult();
        _ = await Assert.That(await waiting.ConfigureAwait(false)).IsFalse();
    }

    [Test]
    public async Task WithTimeoutAsync_TimeoutTooLarge_ThrowsArgumentOutOfRangeException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var testCode = async () =>
            await pending
                .Task.WithTimeoutAsync(TimeSpan.FromMilliseconds(uint.MaxValue), cancellationToken)
                .ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<ArgumentOutOfRangeException>("delay", testCode);
    }
}
