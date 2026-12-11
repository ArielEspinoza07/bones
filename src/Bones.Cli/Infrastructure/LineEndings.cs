using System.Text;

namespace Bones.Cli.Infrastructure;

/// <summary>
/// The SDK writes CRLF on Windows when it creates or edits a file, such as a solution or a project file. Files that
/// used LF, and new files, are converted back to LF; a file that already used CRLF is left as it was.
/// </summary>
public static class LineEndings
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Runs a command that writes <paramref name="files"/>, then restores LF in those that did not use CRLF.</summary>
    public static async Task KeepLfAsync(IReadOnlyList<string> files, Func<Task> command, CancellationToken ct)
    {
        var usedCrlf = new Dictionary<string, bool>();
        foreach (var file in files)
            usedCrlf[file] = File.Exists(file) && (await ReadAsync(file, ct)).Text.Contains("\r\n", StringComparison.Ordinal);

        await command();

        foreach (var (file, crlf) in usedCrlf)
        {
            if (crlf || !File.Exists(file))
                continue;

            var (text, encoding) = await ReadAsync(file, ct);
            if (text.Contains('\r', StringComparison.Ordinal))
                await File.WriteAllTextAsync(file, text.Replace("\r\n", "\n", StringComparison.Ordinal), encoding, ct);
        }
    }

    // Keeps the encoding, including a UTF-8 byte order mark when the file has one.
    private static async Task<(string Text, Encoding Encoding)> ReadAsync(string file, CancellationToken ct)
    {
        using var reader = new StreamReader(file, Utf8WithoutBom, detectEncodingFromByteOrderMarks: true);
        var text = await reader.ReadToEndAsync(ct);

        return (text, reader.CurrentEncoding);
    }
}
