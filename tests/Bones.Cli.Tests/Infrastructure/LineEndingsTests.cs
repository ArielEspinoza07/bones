using System.Text;

using Bones.Cli.Infrastructure;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Infrastructure;

public sealed class LineEndingsTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();

    [Fact]
    public async Task Converts_a_new_file_written_with_crlf_to_lf()
    {
        var file = Path.Combine(_repo.Root, "new.slnx");

        await LineEndings.KeepLfAsync([file], () => File.WriteAllTextAsync(file, "<Solution>\r\n</Solution>\r\n", Ct), Ct);

        Assert.Equal("<Solution>\n</Solution>\n", File.ReadAllText(file));
    }

    [Fact]
    public async Task Restores_lf_in_a_file_the_command_rewrote_with_crlf()
    {
        var file = _repo.WithFile("Acme.csproj", "<Project>\n</Project>\n");

        await LineEndings.KeepLfAsync([file], () => File.WriteAllTextAsync(file, "<Project>\r\n  <A />\r\n</Project>\r\n", Ct), Ct);

        Assert.Equal("<Project>\n  <A />\n</Project>\n", File.ReadAllText(file));
    }

    [Fact]
    public async Task Leaves_a_file_that_already_used_crlf_as_it_was()
    {
        var file = _repo.WithFile("Legacy.csproj", "<Project>\r\n</Project>\r\n");

        await LineEndings.KeepLfAsync([file], () => File.WriteAllTextAsync(file, "<Project>\r\n  <A />\r\n</Project>\r\n", Ct), Ct);

        Assert.Equal("<Project>\r\n  <A />\r\n</Project>\r\n", File.ReadAllText(file));
    }

    [Fact]
    public async Task Keeps_a_utf8_byte_order_mark()
    {
        var file = Path.Combine(_repo.Root, "WithBom.csproj");
        var utf8WithBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);

        await LineEndings.KeepLfAsync([file], () => File.WriteAllTextAsync(file, "<Project>\r\n</Project>", utf8WithBom, Ct), Ct);

        var bytes = File.ReadAllBytes(file);
        Assert.Equal(utf8WithBom.GetPreamble(), bytes[..3]);
        Assert.Equal("<Project>\n</Project>", File.ReadAllText(file));
    }

    public void Dispose() => _repo.Dispose();
}
