#if NET8_0_OR_GREATER
namespace NetEvolve.Extensions.Tasks.Tests.Unit;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;

[UnitTest]
[ExcludeFromCodeCoverage]
public class TaskExtensionsTimeProviderTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromMinutes(5);

    [Test]
    public async Task WithTimeoutAsync_Task_TimeProviderNull_ArgumentNullException()
    {
        var testCode = async () =>
            await Task.CompletedTask.WithTimeoutAsync(_timeout, timeProvider: null!).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<ArgumentNullException>("timeProvider", testCode);
    }

    [Test]
    public async Task WithTimeoutAsync_Task_TimerFires_ReturnsFalse(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var provider = new ManualTimeProvider();
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiting = pending.Task.WithTimeoutAsync(_timeout, provider, cancellationToken);
        _ = await Assert.That(waiting.IsCompleted).IsFalse();
        _ = await Assert.That(provider.DueTime).IsEqualTo(_timeout);

        provider.Fire();
        _ = await Assert.That(await waiting.ConfigureAwait(false)).IsFalse();
    }

    [Test]
    public async Task WithTimeoutAsync_Task_CompletesBeforeTimerFires_ReturnsTrue(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var provider = new ManualTimeProvider();
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiting = pending.Task.WithTimeoutAsync(_timeout, provider, cancellationToken);
        pending.SetResult();

        _ = await Assert.That(await waiting.ConfigureAwait(false)).IsTrue();
    }

    [Test]
    public async Task WithTimeoutAsync_Task_CanceledWhileWaiting_ThrowsExactOperationCanceledException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var provider = new ManualTimeProvider();
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var waiting = pending.Task.WithTimeoutAsync(_timeout, provider, cts.Token);
        await cts.CancelAsync().ConfigureAwait(false);

        var testCode = async () => await waiting.ConfigureAwait(false);
        var exception = await Assert.ThrowsAsync<OperationCanceledException>(testCode);
        _ = await Assert.That(exception!.GetType()).IsEqualTo(typeof(OperationCanceledException));
        _ = await Assert.That(exception.CancellationToken).IsEqualTo(cts.Token);
    }

    [Test]
    public async Task WithTimeoutAsync_TaskOfT_TimerFires_ReturnsFalseAndLateResult(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var provider = new ManualTimeProvider();
        var pending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiting = pending.Task.WithTimeoutAsync(_timeout, provider, cancellationToken);
        provider.Fire();
        pending.SetResult(1);

        var (completedInTime, result) = await waiting.ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsFalse();
        _ = await Assert.That(result).IsEqualTo(1);
    }

    [Test]
    public async Task WithTimeoutAsync_ValueTask_TimerFires_ReturnsFalse(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var provider = new ManualTimeProvider();
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiting = new ValueTask(pending.Task).WithTimeoutAsync(_timeout, provider, cancellationToken).AsTask();
        _ = await Assert.That(waiting.IsCompleted).IsFalse();

        provider.Fire();
        _ = await Assert.That(await waiting.ConfigureAwait(false)).IsFalse();
    }

    [Test]
    public async Task WithTimeoutAsync_ValueTaskOfT_TimerFires_ReturnsFalseAndLateResult(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var provider = new ManualTimeProvider();
        var pending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiting = new ValueTask<int>(pending.Task).WithTimeoutAsync(_timeout, provider, cancellationToken).AsTask();
        provider.Fire();
        pending.SetResult(1);

        var (completedInTime, result) = await waiting.ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsFalse();
        _ = await Assert.That(result).IsEqualTo(1);
    }

    [Test]
    public async Task WithTimeoutAsync_DefaultLiteral_BindsToCancellationTokenOverload()
    {
        // Must keep compiling: `default` is a CancellationToken here, not a null TimeProvider.
        var completedInTime = await Task.CompletedTask.WithTimeoutAsync(_timeout, default).ConfigureAwait(false);
        _ = await Assert.That(completedInTime).IsTrue();
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private TimerCallback? _callback;
        private object? _state;

        public TimeSpan DueTime { get; private set; }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            _callback = callback;
            _state = state;
            DueTime = dueTime;
            return new NoopTimer();
        }

        public void Fire() => _callback!(_state);

        private sealed class NoopTimer : ITimer
        {
            public bool Change(TimeSpan dueTime, TimeSpan period) => true;

            public void Dispose() { }

            public ValueTask DisposeAsync() => default;
        }
    }
}
#endif
