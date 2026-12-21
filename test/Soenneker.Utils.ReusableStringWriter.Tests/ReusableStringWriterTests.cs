using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Utils.ReusableStringWriter.Tests;

public sealed class ReusableStringWriterTests
{
    [Test]
    public async Task Writes_preserve_custom_newlines_and_reset(CancellationToken cancellationToken)
    {
        using var writer = new ReusableStringWriter { NewLine = "|" };
        var input = new StringBuilder();
        for (int i = 0; i < 10_000; i++)
            input.Append((char)('a' + i % 26));

        writer.WriteLine("abc".AsSpan(1));
        writer.WriteLine(input);
        writer.WriteLine((StringBuilder?)null);
        await writer.WriteAsync("end".AsMemory(), cancellationToken);
        string expected = "bc|" + input + "||end";
        if (writer.Finish() != expected || writer.Finish() != expected)
            throw new InvalidOperationException("Unexpected writer contents.");

        writer.Reset();
        writer.Write("fresh".AsSpan());
        if (writer.Finish() != "fresh")
            throw new InvalidOperationException("Reset retained old contents.");
    }

    [Test]
    public async Task Builder_writes_honor_cancellation_and_closed_writers(CancellationToken cancellationToken)
    {
        using var writer = new ReusableStringWriter { NewLine = "|" };
        var value = new StringBuilder("body");
        if (!writer.WriteLineAsync(value, new CancellationToken(true)).IsCanceled || writer.Finish() != string.Empty)
            throw new InvalidOperationException("Canceled writes must not append data.");

        await writer.WriteAsync(value, cancellationToken);
        await writer.WriteLineAsync(value, cancellationToken);
        if (writer.Finish() != "bodybody|")
            throw new InvalidOperationException("Unexpected asynchronous output.");

        writer.Dispose();
        Task write = writer.WriteAsync(value, cancellationToken);
        try
        {
            await write;
            throw new InvalidOperationException("Expected an asynchronous disposal error.");
        }
        catch (ObjectDisposedException)
        {
        }
    }

    [Test]
    public void Closed_writer_rejects_new_content()
    {
        var writer = new ReusableStringWriter();
        writer.Dispose();
        writer.Write((StringBuilder?)null);
        try
        {
            writer.Write("closed".AsSpan());
            throw new InvalidOperationException("A closed writer accepted a span.");
        }
        catch (ObjectDisposedException)
        {
        }

        try
        {
            writer.Write(new StringBuilder("closed"));
            throw new InvalidOperationException("A closed writer accepted a builder.");
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
