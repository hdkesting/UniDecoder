namespace UniDecoderBlazorServer.Tests;

using Bunit;

/// <summary>
/// Test context wrapper for bUnit.
/// Read more about using <see cref="BunitTestContext"/> <seealso href="https://bunit.dev/docs/getting-started/writing-tests.html#remove-boilerplate-code-from-tests">here</seealso>.
/// </summary>
/// <remarks>MSTest creates a new instance per test and disposes it afterwards, which disposes the bUnit context.</remarks>
public abstract class BunitTestContext : BunitContext
{
}
