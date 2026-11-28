#pragma warning disable CA2012 // Use ValueTasks correctly - intentional for testing WhenAll behavior

namespace NetEvolve.Extensions.Tasks.Tests.Unit;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;

[UnitTest]
[ExcludeFromCodeCoverage]
public class ValueTaskExtensionsWhenAllArityTests
{
    [Test]
    public async Task WhenAll_TwoTasksAlreadyCompleted_CompletesSynchronously(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var task = WhenAllOfTwo(ValueTask.CompletedTask, ValueTask.CompletedTask);

        _ = await Assert.That(task.IsCompletedSuccessfully).IsTrue();
        await task.ConfigureAwait(false);
    }

    [Test]
    public async Task WhenAll_ThreeTasksAlreadyCompleted_CompletesSynchronously(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var task = WhenAllOfThree(ValueTask.CompletedTask, ValueTask.CompletedTask, ValueTask.CompletedTask);

        _ = await Assert.That(task.IsCompletedSuccessfully).IsTrue();
        await task.ConfigureAwait(false);
    }

    [Test]
    public async Task WhenAll_TwoTasksCompletedAndPending_WaitsForAllToComplete(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = WhenAllOfTwo(ValueTask.CompletedTask, new ValueTask(pending.Task));

        _ = await Assert.That(task.IsCompleted).IsFalse();

        pending.SetResult();
        await task.ConfigureAwait(false);
    }

    [Test]
    public async Task WhenAll_ThreeTasksCompletedAndPending_WaitsForAllToComplete(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var third = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = WhenAllOfThree(new ValueTask(first.Task), ValueTask.CompletedTask, new ValueTask(third.Task));

        _ = await Assert.That(task.IsCompleted).IsFalse();

        third.SetResult();

        _ = await Assert.That(task.IsCompleted).IsFalse();

        first.SetResult();
        await task.ConfigureAwait(false);
    }

    [Test]
    public async Task WhenAll_TwoTasksSingleFaulted_ThrowsOriginalException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("second");

        var testCode = async () =>
            await ValueTask.WhenAll(ValueTask.CompletedTask, ValueTask.FromException(expected)).ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_ThreeTasksMultipleFaulted_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = new InvalidOperationException("first");
        var third = new NotSupportedException("third");

        var testCode = async () =>
            await ValueTask
                .WhenAll(ValueTask.FromException(first), ValueTask.CompletedTask, ValueTask.FromException(third))
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<AggregateException>(testCode);
        _ = await Assert.That(exception!.InnerExceptions.Count).IsEqualTo(2);
        _ = await Assert.That(exception.InnerExceptions[0]).IsSameReferenceAs(first);
        _ = await Assert.That(exception.InnerExceptions[1]).IsSameReferenceAs(third);
    }

    [Test]
    public async Task WhenAll_TwoTasksBothCanceled_ThrowsOperationCanceledException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var canceled = new CancellationToken(canceled: true);

        var task = ValueTask.WhenAll(ValueTask.FromCanceled(canceled), ValueTask.FromCanceled(canceled));
        var testCode = async () => await task.ConfigureAwait(false);

        _ = await Assert.ThrowsAsync<OperationCanceledException>(testCode);
        _ = await Assert.That(task.IsCanceled).IsTrue();
    }

    [Test]
    public async Task WhenAll_ThreeTasksFirstFaulted_AwaitsRemainingTasks(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("first");
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = ValueTask.WhenAll(
            ValueTask.FromException(expected),
            ValueTask.CompletedTask,
            new ValueTask(pending.Task)
        );

        _ = await Assert.That(task.IsCompleted).IsFalse();

        pending.SetResult();
        var testCode = async () => await task.ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_TwoGenericTasksAlreadyCompleted_CompletesSynchronously(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var task = WhenAllOfTwo(new ValueTask<int>(1), new ValueTask<int>(2));

        _ = await Assert.That(task.IsCompletedSuccessfully).IsTrue();

        var results = await task.ConfigureAwait(false);

        _ = await Assert.That(results.Length).IsEqualTo(2);
        _ = await Assert.That(results[0]).IsEqualTo(1);
        _ = await Assert.That(results[1]).IsEqualTo(2);
    }

    [Test]
    public async Task WhenAll_ThreeGenericTasksCompletedOutOfOrder_ReturnsResultsInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var third = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = WhenAllOfThree(
            new ValueTask<int>(first.Task),
            new ValueTask<int>(2),
            new ValueTask<int>(third.Task)
        );

        _ = await Assert.That(task.IsCompleted).IsFalse();

        third.SetResult(3);

        _ = await Assert.That(task.IsCompleted).IsFalse();

        first.SetResult(1);
        var results = await task.ConfigureAwait(false);

        _ = await Assert.That(results.Length).IsEqualTo(3);
        _ = await Assert.That(results[0]).IsEqualTo(1);
        _ = await Assert.That(results[1]).IsEqualTo(2);
        _ = await Assert.That(results[2]).IsEqualTo(3);
    }

    [Test]
    public async Task WhenAll_TwoGenericTasksSingleFaulted_ThrowsOriginalException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("second");

        var testCode = async () =>
            await ValueTask<int>
                .WhenAll(new ValueTask<int>(1), ValueTask.FromException<int>(expected))
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_ThreeGenericTasksMultipleFaulted_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = new InvalidOperationException("first");
        var third = new NotSupportedException("third");

        var testCode = async () =>
            await ValueTask<int>
                .WhenAll(
                    ValueTask.FromException<int>(first),
                    new ValueTask<int>(2),
                    ValueTask.FromException<int>(third)
                )
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<AggregateException>(testCode);
        _ = await Assert.That(exception!.InnerExceptions.Count).IsEqualTo(2);
        _ = await Assert.That(exception.InnerExceptions[0]).IsSameReferenceAs(first);
        _ = await Assert.That(exception.InnerExceptions[1]).IsSameReferenceAs(third);
    }

    [Test]
    public async Task WhenAll_TwoGenericTasksBothCanceled_ThrowsOperationCanceledException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var canceled = new CancellationToken(canceled: true);

        var task = ValueTask<int>.WhenAll(ValueTask.FromCanceled<int>(canceled), ValueTask.FromCanceled<int>(canceled));
        var testCode = async () => await task.ConfigureAwait(false);

        _ = await Assert.ThrowsAsync<OperationCanceledException>(testCode);
        _ = await Assert.That(task.IsCanceled).IsTrue();
    }

    [Test]
    public async Task WhenAll_ThreeGenericTasksFirstFaulted_AwaitsRemainingTasks(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("first");
        var pending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = ValueTask<int>.WhenAll(
            ValueTask.FromException<int>(expected),
            new ValueTask<int>(2),
            new ValueTask<int>(pending.Task)
        );

        _ = await Assert.That(task.IsCompleted).IsFalse();

        pending.SetResult(3);
        var testCode = async () => await task.ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_TwoHeterogeneousTasksAlreadyCompleted_CompletesSynchronously(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var task = WhenAllOfTwo(new ValueTask<int>(1), new ValueTask<string>("two"));

        _ = await Assert.That(task.IsCompletedSuccessfully).IsTrue();

        var (number, text) = await task.ConfigureAwait(false);

        _ = await Assert.That(number).IsEqualTo(1);
        _ = await Assert.That(text).IsEqualTo("two");
    }

    [Test]
    public async Task WhenAll_TwoTasksOfSameResultTypeViaValueTask_ReturnsTuple(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (first, second) = await WhenAllAsTuple(new ValueTask<int>(1), new ValueTask<int>(2)).ConfigureAwait(false);

        _ = await Assert.That(first).IsEqualTo(1);
        _ = await Assert.That(second).IsEqualTo(2);
    }

    [Test]
    public async Task WhenAll_ThreeHeterogeneousTasksCompletedOutOfOrder_ReturnsResultsInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var third = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = WhenAllOfThree(
            new ValueTask<int>(first.Task),
            new ValueTask<string>("two"),
            new ValueTask<bool>(third.Task)
        );

        _ = await Assert.That(task.IsCompleted).IsFalse();

        third.SetResult(true);

        _ = await Assert.That(task.IsCompleted).IsFalse();

        first.SetResult(1);
        var (number, text, flag) = await task.ConfigureAwait(false);

        _ = await Assert.That(number).IsEqualTo(1);
        _ = await Assert.That(text).IsEqualTo("two");
        _ = await Assert.That(flag).IsTrue();
    }

    [Test]
    public async Task WhenAll_FourHeterogeneousTasksCompletedOutOfOrder_ReturnsResultsInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var second = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var fourth = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = WhenAllOfFour(
            new ValueTask<int>(1),
            new ValueTask<string>(second.Task),
            new ValueTask<bool>(true),
            new ValueTask<long>(fourth.Task)
        );

        _ = await Assert.That(task.IsCompleted).IsFalse();

        fourth.SetResult(4L);

        _ = await Assert.That(task.IsCompleted).IsFalse();

        second.SetResult("two");
        var (number, text, flag, big) = await task.ConfigureAwait(false);

        _ = await Assert.That(number).IsEqualTo(1);
        _ = await Assert.That(text).IsEqualTo("two");
        _ = await Assert.That(flag).IsTrue();
        _ = await Assert.That(big).IsEqualTo(4L);
    }

    [Test]
    public async Task WhenAll_TwoHeterogeneousTasksSingleFaulted_ThrowsOriginalException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("second");

        var testCode = async () =>
            await ValueTask
                .WhenAll(new ValueTask<int>(1), ValueTask.FromException<string>(expected))
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_FourHeterogeneousTasksMultipleFaulted_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var second = new InvalidOperationException("second");
        var fourth = new NotSupportedException("fourth");

        var testCode = async () =>
            await ValueTask
                .WhenAll(
                    new ValueTask<int>(1),
                    ValueTask.FromException<string>(second),
                    new ValueTask<bool>(true),
                    ValueTask.FromException<long>(fourth)
                )
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<AggregateException>(testCode);
        _ = await Assert.That(exception!.InnerExceptions.Count).IsEqualTo(2);
        _ = await Assert.That(exception.InnerExceptions[0]).IsSameReferenceAs(second);
        _ = await Assert.That(exception.InnerExceptions[1]).IsSameReferenceAs(fourth);
    }

    [Test]
    public async Task WhenAll_ThreeHeterogeneousTasksMultipleCanceled_ThrowsOperationCanceledException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var canceled = new CancellationToken(canceled: true);

        var task = ValueTask.WhenAll(
            ValueTask.FromCanceled<int>(canceled),
            new ValueTask<string>("two"),
            ValueTask.FromCanceled<bool>(canceled)
        );
        var testCode = async () => await task.ConfigureAwait(false);

        _ = await Assert.ThrowsAsync<OperationCanceledException>(testCode);
        _ = await Assert.That(task.IsCanceled).IsTrue();
    }

    [Test]
    public async Task WhenAll_ThreeHeterogeneousTasksFirstFaulted_AwaitsRemainingTasks(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("first");
        var pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = ValueTask.WhenAll(
            ValueTask.FromException<int>(expected),
            new ValueTask<string>("two"),
            new ValueTask<bool>(pending.Task)
        );

        _ = await Assert.That(task.IsCompleted).IsFalse();

        pending.SetResult(true);
        var testCode = async () => await task.ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_ThreeTasksAllFaulted_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var e0 = new InvalidOperationException("0");
        var e1 = new InvalidOperationException("1");
        var e2 = new InvalidOperationException("2");

        var testCode = async () =>
            await ValueTask
                .WhenAll(ValueTask.FromException(e0), ValueTask.FromException(e1), ValueTask.FromException(e2))
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<AggregateException>(testCode);
        _ = await Assert.That(exception!.InnerExceptions.Count).IsEqualTo(3);
        _ = await Assert.That(exception.InnerExceptions[0]).IsSameReferenceAs(e0);
        _ = await Assert.That(exception.InnerExceptions[1]).IsSameReferenceAs(e1);
        _ = await Assert.That(exception.InnerExceptions[2]).IsSameReferenceAs(e2);
    }

    [Test]
    public async Task WhenAll_ThreeTasksOnlyLastFaulted_ThrowsOriginalException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("last");

        var testCode = async () =>
            await ValueTask
                .WhenAll(ValueTask.CompletedTask, ValueTask.CompletedTask, ValueTask.FromException(expected))
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_ThreeGenericTasksAllFaulted_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var e0 = new InvalidOperationException("0");
        var e1 = new InvalidOperationException("1");
        var e2 = new InvalidOperationException("2");

        var testCode = async () =>
            await ValueTask<int>
                .WhenAll(
                    ValueTask.FromException<int>(e0),
                    ValueTask.FromException<int>(e1),
                    ValueTask.FromException<int>(e2)
                )
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<AggregateException>(testCode);
        _ = await Assert.That(exception!.InnerExceptions.Count).IsEqualTo(3);
        _ = await Assert.That(exception.InnerExceptions[0]).IsSameReferenceAs(e0);
        _ = await Assert.That(exception.InnerExceptions[1]).IsSameReferenceAs(e1);
        _ = await Assert.That(exception.InnerExceptions[2]).IsSameReferenceAs(e2);
    }

    [Test]
    public async Task WhenAll_ThreeGenericTasksOnlyLastFaulted_ThrowsOriginalException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("last");

        var testCode = async () =>
            await ValueTask<int>
                .WhenAll(new ValueTask<int>(1), new ValueTask<int>(1), ValueTask.FromException<int>(expected))
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_TwoHeterogeneousTasksAllFaulted_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var e0 = new InvalidOperationException("0");
        var e1 = new InvalidOperationException("1");

        var testCode = async () =>
            await ValueTask
                .WhenAll(ValueTask.FromException<int>(e0), ValueTask.FromException<string>(e1))
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<AggregateException>(testCode);
        _ = await Assert.That(exception!.InnerExceptions.Count).IsEqualTo(2);
        _ = await Assert.That(exception.InnerExceptions[0]).IsSameReferenceAs(e0);
        _ = await Assert.That(exception.InnerExceptions[1]).IsSameReferenceAs(e1);
    }

    [Test]
    public async Task WhenAll_TwoHeterogeneousTasksOnlyLastFaulted_ThrowsOriginalException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("last");

        var testCode = async () =>
            await ValueTask
                .WhenAll(new ValueTask<int>(1), ValueTask.FromException<string>(expected))
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_ThreeHeterogeneousTasksAllFaulted_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var e0 = new InvalidOperationException("0");
        var e1 = new InvalidOperationException("1");
        var e2 = new InvalidOperationException("2");

        var testCode = async () =>
            await ValueTask
                .WhenAll(
                    ValueTask.FromException<int>(e0),
                    ValueTask.FromException<string>(e1),
                    ValueTask.FromException<bool>(e2)
                )
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<AggregateException>(testCode);
        _ = await Assert.That(exception!.InnerExceptions.Count).IsEqualTo(3);
        _ = await Assert.That(exception.InnerExceptions[0]).IsSameReferenceAs(e0);
        _ = await Assert.That(exception.InnerExceptions[1]).IsSameReferenceAs(e1);
        _ = await Assert.That(exception.InnerExceptions[2]).IsSameReferenceAs(e2);
    }

    [Test]
    public async Task WhenAll_ThreeHeterogeneousTasksOnlyLastFaulted_ThrowsOriginalException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("last");

        var testCode = async () =>
            await ValueTask
                .WhenAll(new ValueTask<int>(1), new ValueTask<string>("a"), ValueTask.FromException<bool>(expected))
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    [Test]
    public async Task WhenAll_FourHeterogeneousTasksAllFaulted_ThrowsAggregateExceptionInInputOrder(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var e0 = new InvalidOperationException("0");
        var e1 = new InvalidOperationException("1");
        var e2 = new InvalidOperationException("2");
        var e3 = new InvalidOperationException("3");

        var testCode = async () =>
            await ValueTask
                .WhenAll(
                    ValueTask.FromException<int>(e0),
                    ValueTask.FromException<string>(e1),
                    ValueTask.FromException<bool>(e2),
                    ValueTask.FromException<long>(e3)
                )
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<AggregateException>(testCode);
        _ = await Assert.That(exception!.InnerExceptions.Count).IsEqualTo(4);
        _ = await Assert.That(exception.InnerExceptions[0]).IsSameReferenceAs(e0);
        _ = await Assert.That(exception.InnerExceptions[1]).IsSameReferenceAs(e1);
        _ = await Assert.That(exception.InnerExceptions[2]).IsSameReferenceAs(e2);
        _ = await Assert.That(exception.InnerExceptions[3]).IsSameReferenceAs(e3);
    }

    [Test]
    public async Task WhenAll_FourHeterogeneousTasksOnlyLastFaulted_ThrowsOriginalException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expected = new InvalidOperationException("last");

        var testCode = async () =>
            await ValueTask
                .WhenAll(
                    new ValueTask<int>(1),
                    new ValueTask<string>("a"),
                    new ValueTask<bool>(true),
                    ValueTask.FromException<long>(expected)
                )
                .ConfigureAwait(false);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(testCode);
        _ = await Assert.That(exception).IsSameReferenceAs(expected);
    }

    // The explicit return types are the compile-time proof of the overload binding:
    // none of these would compile if the call bound to a different overload family.
    private static ValueTask WhenAllOfTwo(ValueTask task1, ValueTask task2) => ValueTask.WhenAll(task1, task2);

    private static ValueTask WhenAllOfThree(ValueTask task1, ValueTask task2, ValueTask task3) =>
        ValueTask.WhenAll(task1, task2, task3);

    private static ValueTask<int[]> WhenAllOfTwo(ValueTask<int> task1, ValueTask<int> task2) =>
        ValueTask<int>.WhenAll(task1, task2);

    private static ValueTask<int[]> WhenAllOfThree(ValueTask<int> task1, ValueTask<int> task2, ValueTask<int> task3) =>
        ValueTask<int>.WhenAll(task1, task2, task3);

    private static ValueTask<(int, int)> WhenAllAsTuple(ValueTask<int> task1, ValueTask<int> task2) =>
        ValueTask.WhenAll(task1, task2);

    private static ValueTask<(int, string)> WhenAllOfTwo(ValueTask<int> task1, ValueTask<string> task2) =>
        ValueTask.WhenAll(task1, task2);

    private static ValueTask<(int, string, bool)> WhenAllOfThree(
        ValueTask<int> task1,
        ValueTask<string> task2,
        ValueTask<bool> task3
    ) => ValueTask.WhenAll(task1, task2, task3);

    private static ValueTask<(int, string, bool, long)> WhenAllOfFour(
        ValueTask<int> task1,
        ValueTask<string> task2,
        ValueTask<bool> task3,
        ValueTask<long> task4
    ) => ValueTask.WhenAll(task1, task2, task3, task4);
}
