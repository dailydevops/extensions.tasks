namespace NetEvolve.Extensions.Tasks.Tests.Unit;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;

[UnitTest]
[ExcludeFromCodeCoverage]
public class TaskExtensionsValueTaskTimespanTests
{
    [Test]
    public async Task WithTimeoutAsync_CompletedInTimeTrue_Expected(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeout = TimeSpan.FromMilliseconds(1000);

        var completedInTime = await TestMethod(cancellationToken)
            .WithTimeoutAsync(timeout, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsTrue();

        static async ValueTask TestMethod(CancellationToken token = default) =>
            await Task.Delay(20, cancellationToken: token).ConfigureAwait(false);
    }

    [Test]
    public async Task WithTimeoutAsync_CompletedInTimeFalse_Expected(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeout = TimeSpan.FromMilliseconds(20);
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var completedInTime = await new ValueTask(pending.Task)
            .WithTimeoutAsync(timeout, cancellationToken: cancellationToken)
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

        var waiting = new ValueTask(pending.Task).WithTimeoutAsync(timeout, cts.Token).AsTask();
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

        var timeout = TimeSpan.FromMilliseconds(1000);

        var completedInTime = await TestMethod()
            .WithTimeoutAsync(timeout, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsTrue();

        static ValueTask TestMethod() => ValueTask.CompletedTask;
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

        static ValueTask TestMethod() => ValueTask.CompletedTask;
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

        static async ValueTask TestMethod(CancellationToken token = default) =>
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

        static async ValueTask TestMethod(CancellationToken token = default) =>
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

        static async ValueTask TestMethod(CancellationToken token = default) =>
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

        static async ValueTask TestMethod(CancellationToken token = default)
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

        static async ValueTask TestMethod(CancellationToken token = default)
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

        var waiting = new ValueTask(pending.Task).WithTimeoutAsync(TimeSpan.FromMinutes(1), cts.Token).AsTask();
        cts.CancelAfter(20);

        var testCode = async () => await waiting.ConfigureAwait(false);
        var exception = await Assert.ThrowsAsync<OperationCanceledException>(testCode);

        // Not a derived TaskCanceledException.
        _ = await Assert.That(exception!.GetType()).IsEqualTo(typeof(OperationCanceledException));
    }

    [Test]
    public async Task WithTimeoutAsync_TaskFaultsWithTimeoutException_ThrowsSameException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new TimeoutException("source");
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiting = new ValueTask(pending.Task).WithTimeoutAsync(TimeSpan.FromMinutes(1), cancellationToken).AsTask();
        pending.SetException(expected);

        var testCode = async () => await waiting.ConfigureAwait(false);
        var exception = await Assert.ThrowsAsync<TimeoutException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }
}
