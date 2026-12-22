using Haversack.DocsSite;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.DocsSite;

public sealed class SiteFilesTests : IDisposable
{
    private readonly string _above = Directory.CreateTempSubdirectory("site-files-").FullName;
    private readonly string _site;

    public SiteFilesTests()
    {
        _site = Path.Combine(_above, "site");
        Write("index.html");
        Write("guides/index.html");
        Write("guides/une page.html");
    }

    public void Dispose() => Directory.Delete(_above, recursive: true);

    [Theory]
    [InlineData("/", "index.html")]
    [InlineData("/guides", "guides/index.html")]
    [InlineData("/guides/", "guides/index.html")]
    [InlineData("/guides/index.html", "guides/index.html")]
    [InlineData("/guides/une%20page.html", "guides/une page.html")]
    public void AnAddressOfTheSite_FindsItsFile(string address, string file) =>
        new SiteFiles(_site).At(address).ShouldBe(Path.GetFullPath(Path.Combine(_site, file)));

    [Fact]
    public void AFileBesideTheSite_IsNotFound()
    {
        File.WriteAllText(Path.Combine(_above, "neighbour.html"), "");
        var files = new SiteFiles(_site);

        files.At("/..%2fneighbour.html").ShouldBeNull();
        files.At("/index.html").ShouldNotBeNull();
    }

    [Fact]
    public void AnAddressThatDiffersOnlyByCase_IsNotFound()
    {
        var files = new SiteFiles(_site);

        files.At("/INDEX.html").ShouldBeNull();
        files.At("/index.html").ShouldNotBeNull();
    }

    [Fact]
    public void AFileAddedToTheSiteAfterConstruction_IsNotFound()
    {
        var files = new SiteFiles(_site);

        Write("late.html");

        files.At("/late.html").ShouldBeNull("An address is looked up among the files listed at construction: it never reaches the disk.");
        files.At("/index.html").ShouldNotBeNull();
    }

    private void Write(string file)
    {
        var path = Path.Combine(_site, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
    }
}
