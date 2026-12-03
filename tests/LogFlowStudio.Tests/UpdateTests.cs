using LogFlowStudio.Core;

namespace LogFlowStudio.Tests;

public class UpdateTests
{
    private const string Latest = """
        {
          "tag_name": "v1.2.0",
          "html_url": "https://github.com/owner/LogFlowStudio/releases/tag/v1.2.0",
          "draft": false,
          "prerelease": false,
          "assets": [
            { "name": "notes.txt", "browser_download_url": "https://example.com/notes.txt", "size": 10 },
            { "name": "LogFlowStudio-win-x64.zip", "browser_download_url": "https://example.com/app.zip", "size": 73600664,
              "digest": "sha256:ABCDEF0123" }
          ]
        }
        """;

    [Fact]
    public void ParsesTheLatestRelease()
    {
        var release = ReleaseInfo.Parse(Latest)!;
        Assert.Equal(new Version(1, 2, 0), release.Version);
        Assert.Equal("1.2.0", release.VersionText);
        Assert.Equal("https://github.com/owner/LogFlowStudio/releases/tag/v1.2.0", release.PageUrl);
        Assert.Equal("https://example.com/app.zip", release.DownloadUrl);
        Assert.Equal(73600664, release.DownloadSize);
        Assert.Equal("abcdef0123", release.Sha256);
    }

    [Theory]
    [InlineData("1.0.1.0", true)]
    [InlineData("1.1.9.0", true)]
    [InlineData("1.2.0.0", false)]
    [InlineData("1.2.0", false)]
    [InlineData("2.0.0.0", false)]
    public void ComparesWithTheRunningVersion(string current, bool newer) =>
        Assert.Equal(newer, ReleaseInfo.Parse(Latest)!.IsNewerThan(Version.Parse(current)));

    [Theory]
    [InlineData("v1.0.2", "1.0.2")]
    [InlineData("1.3", "1.3.0")]
    [InlineData(" V2.0.0 ", "2.0.0")]
    public void ReadsVersionTags(string tag, string expected) =>
        Assert.Equal(Version.Parse(expected), ReleaseInfo.ParseVersion(tag));

    [Theory]
    [InlineData("")]
    [InlineData("latest")]
    [InlineData(null)]
    public void RejectsOtherTags(string? tag) => Assert.Null(ReleaseInfo.ParseVersion(tag));

    [Fact]
    public void ReleaseWithoutThePackageHasNoDownload()
    {
        var release = ReleaseInfo.Parse("""{ "tag_name": "v1.0.5", "html_url": "https://x/y", "assets": [] }""")!;
        Assert.Null(release.DownloadUrl);
        Assert.Null(release.Sha256);
    }

    [Theory]
    [InlineData("""{ "message": "Not Found" }""")]
    [InlineData("""{ "tag_name": "v9.0.0", "html_url": "https://x/y", "prerelease": true }""")]
    [InlineData("not json")]
    [InlineData("[]")]
    public void IgnoresUnusableAnswers(string json) => Assert.Null(ReleaseInfo.Parse(json));
}
