#if !NET9_0_OR_GREATER
#pragma warning disable NE0002 // The compiler requires this exact namespace.
namespace System.Runtime.CompilerServices;

/// <summary>
/// Polyfill for target frameworks older than .NET 9. The compiler recognizes the attribute by name.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
[AttributeUsage(
    AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Property,
    AllowMultiple = false,
    Inherited = false
)]
internal sealed class OverloadResolutionPriorityAttribute(int priority) : Attribute
{
    public int Priority { get; } = priority;
}
#endif
