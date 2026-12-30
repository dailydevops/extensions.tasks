namespace NetEvolve.Extensions.Tasks.Tests.Unit;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;

/// <summary>A task that already failed or was canceled before the call must never be reported as completed in time.</summary>
[UnitTest]
[ExcludeFromCodeCoverage]
public class TaskExtensionsAlreadyFailedTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    private static Task Failed => Task.FromException(new NotSupportedException());

    private static Task Canceled => Task.FromCanceled(new CancellationToken(true));

    [Test]
    public async Task WithTimeoutAsync_TaskInt_Throws()
    {
        _ = await Assert.ThrowsAsync<NotSupportedException>(async () =>
            await Failed.WithTimeoutAsync(10_000).ConfigureAwait(false)
        );
        _ = await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await Canceled.WithTimeoutAsync(10_000).ConfigureAwait(false)
        );
    }

    [Test]
    public async Task WithTimeoutAsync_TaskTimeSpan_Throws()
    {
        _ = await Assert.ThrowsAsync<NotSupportedException>(async () =>
            await Failed.WithTimeoutAsync(_timeout).ConfigureAwait(false)
        );
        _ = await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await Canceled.WithTimeoutAsync(_timeout).ConfigureAwait(false)
        );
    }

    [Test]
    public async Task WithTimeoutAsync_ValueTaskInt_Throws()
    {
        _ = await Assert.ThrowsAsync<NotSupportedException>(async () =>
            await new ValueTask(Failed).WithTimeoutAsync(10_000).ConfigureAwait(false)
        );
        _ = await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await new ValueTask(Canceled).WithTimeoutAsync(10_000).ConfigureAwait(false)
        );
    }

    [Test]
    public async Task WithTimeoutAsync_ValueTaskTimeSpan_Throws()
    {
        _ = await Assert.ThrowsAsync<NotSupportedException>(async () =>
            await new ValueTask(Failed).WithTimeoutAsync(_timeout).ConfigureAwait(false)
        );
        _ = await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await new ValueTask(Canceled).WithTimeoutAsync(_timeout).ConfigureAwait(false)
        );
    }

#if NET8_0_OR_GREATER
    [Test]
    public async Task WithTimeoutAsync_TaskTimeProvider_Throws()
    {
        _ = await Assert.ThrowsAsync<NotSupportedException>(async () =>
            await Failed.WithTimeoutAsync(_timeout, TimeProvider.System).ConfigureAwait(false)
        );
        _ = await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await Canceled.WithTimeoutAsync(_timeout, TimeProvider.System).ConfigureAwait(false)
        );
    }

    [Test]
    public async Task WithTimeoutAsync_ValueTaskTimeProvider_Throws()
    {
        _ = await Assert.ThrowsAsync<NotSupportedException>(async () =>
            await new ValueTask(Failed).WithTimeoutAsync(_timeout, TimeProvider.System).ConfigureAwait(false)
        );
        _ = await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await new ValueTask(Canceled).WithTimeoutAsync(_timeout, TimeProvider.System).ConfigureAwait(false)
        );
    }
#endif
}
