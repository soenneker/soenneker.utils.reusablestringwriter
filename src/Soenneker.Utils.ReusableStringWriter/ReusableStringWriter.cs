using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Utils.ReusableStringWriter;

/// <summary>
/// A high-performance, reusable <see cref="StringWriter"/> that avoids unnecessary allocations
/// by clearing and reusing its internal <see cref="StringBuilder"/> instance.
/// </summary>
public sealed class ReusableStringWriter : StringWriter
{
    public ReusableStringWriter() : base(new StringBuilder(256))
    {
    }

    public override void Write(ReadOnlySpan<char> buffer)
    {
        // Preserve StringWriter's closed-writer check without copying through a rented array.
        base.Write(string.Empty);
        GetStringBuilder().Append(buffer);
    }

    public override void WriteLine(ReadOnlySpan<char> buffer)
    {
        Write(buffer);
        WriteLine();
    }

    public override void Write(StringBuilder? value)
    {
        if (value is null)
            return;

        base.Write(string.Empty);
        GetStringBuilder().Append(value);
    }

    public override void WriteLine(StringBuilder? value)
    {
        Write(value);
        WriteLine();
    }

    public override Task WriteAsync(StringBuilder? value, CancellationToken cancellationToken = default) =>
        WriteBuilderAsync(value, false, cancellationToken);

    public override Task WriteLineAsync(StringBuilder? value, CancellationToken cancellationToken = default) =>
        WriteBuilderAsync(value, true, cancellationToken);

    private Task WriteBuilderAsync(StringBuilder? value, bool newLine, CancellationToken cancellationToken)
    {
        if (value is null)
            return newLine ? base.WriteLineAsync(value, cancellationToken) : base.WriteAsync(value, cancellationToken);

        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled(cancellationToken);

        try
        {
            Write(value);
            if (newLine)
                WriteLine();

            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            return Task.FromException(ex);
        }
    }

    /// <summary>
    /// Clears the logical contents while retaining the internal buffer for reuse. Existing characters are not securely erased.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Reset() => GetStringBuilder().Clear();

    /// <summary>
    /// Allocates and returns the accumulated string while leaving the internal buffer and logical contents intact.
    /// </summary>
    /// <returns>The current contents of the internal buffer as a <see cref="string"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string Finish() => ToString();
}
