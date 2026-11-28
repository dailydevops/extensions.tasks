namespace NetEvolve.Extensions.Tasks.Tests.Unit;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;

[UnitTest]
[ExcludeFromCodeCoverage]
public class TaskExtensionsTaskOfTIntTests
{
    [Test]
    public async Task WithTimeoutAsync_ParamTaskNull_ArgumentNullException()
    {
        Task<bool> task = null!;

        var testCode = async () => await task.WithTimeoutAsync(100).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<ArgumentNullException>("task", testCode);
    }

    [Test]
    public async Task WithTimeoutAsync_CompletedInTimeTrue_Expected(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeoutInMilliseconds = 1000;

        var (completedInTime, result) = await TestMethod(cancellationToken)
            .WithTimeoutAsync(timeoutInMilliseconds, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsTrue();
        _ = await Assert.That(result).IsEqualTo(1);

        static async Task<int> TestMethod(CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();

            await Task.Delay(20, cancellationToken: token).ConfigureAwait(false);
            return 1;
        }
    }

    [Test]
    public async Task WithTimeoutAsync_CompletedInTimeFalse_Expected(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeoutInMilliseconds = 20;
        var pending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiting = pending.Task.WithTimeoutAsync(timeoutInMilliseconds, cancellationToken: cancellationToken);

        // Complete the task only after the timeout has elapsed. The result must still be delivered.
        await Task.Delay(250, cancellationToken).ConfigureAwait(false);
        pending.SetResult(1);

        var (completedInTime, result) = await waiting.ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsFalse();
        _ = await Assert.That(result).IsEqualTo(1);
    }

    [Test]
    public async Task WithTimeoutAsync_CanceledWhileWaiting_ThrowsOperationCanceledException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeoutInMilliseconds = 60_000;
        var pending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var waiting = pending.Task.WithTimeoutAsync(timeoutInMilliseconds, cts.Token);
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

        var timeoutInMilliseconds = 20;

        var (completedInTime, result) = await TestMethod()
            .WithTimeoutAsync(timeoutInMilliseconds, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsTrue();
        _ = await Assert.That(result).IsEqualTo(1);

        static Task<int> TestMethod() => Task.FromResult(1);
    }

    [Test]
    public async Task WithTimeoutAsync_TimeoutZeroTaskAlreadyCompleted_ReturnsFalse(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeoutInMilliseconds = 0;

        var (completedInTime, result) = await TestMethod()
            .WithTimeoutAsync(timeoutInMilliseconds, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsFalse();
        _ = await Assert.That(result).IsEqualTo(1);

        static Task<int> TestMethod() => Task.FromResult(1);
    }

    [Test]
    public async Task WithTimeoutAsync_TimeoutInfinite_Expected(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeoutInMilliseconds = Timeout.Infinite;

        var (completedInTime, result) = await TestMethod(cancellationToken)
            .WithTimeoutAsync(timeoutInMilliseconds, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsTrue();
        _ = await Assert.That(result).IsEqualTo(1);

        static async Task<int> TestMethod(CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();

            await Task.Delay(1000, cancellationToken: token).ConfigureAwait(false);
            return 1;
        }
    }

    [Test]
    public async Task WithTimeoutAsync_TimeoutZero_Expected(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeoutInMilliseconds = 0;

        var (completedInTime, result) = await TestMethod(cancellationToken)
            .WithTimeoutAsync(timeoutInMilliseconds, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsFalse();
        _ = await Assert.That(result).IsEqualTo(1);

        static async Task<int> TestMethod(CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();

            await Task.Delay(1000, cancellationToken: token).ConfigureAwait(false);
            return 1;
        }
    }

    [Test]
    public async Task WithTimeoutAsync_TimeoutMinusTwo_ThrowsArgumentOutOfRangeException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeoutInMilliseconds = -2;

        var testCode = async () =>
            await TestMethod(cancellationToken)
                .WithTimeoutAsync(timeoutInMilliseconds, cancellationToken)
                .ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<ArgumentOutOfRangeException>("timeoutInMilliseconds", testCode);

        static async Task<int> TestMethod(CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();

            await Task.Delay(1000, cancellationToken: token).ConfigureAwait(false);
            return 1;
        }
    }
}
