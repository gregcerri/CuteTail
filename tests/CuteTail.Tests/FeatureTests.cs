using CuteTail.Core;

namespace CuteTail.Tests;

public class FeatureTests
{
    private static LogLine Line(string raw) => new LogLineParser().Parse(raw);

    // ---------------------------------------------------------------- message groups

    [Theory]
    [InlineData("Too few features. Features = 10", "Too few features. Features = #")]
    [InlineData("updating check Position of value: 86.393059", "updating check Position of value: #")]
    [InlineData("delta -10.000000 , Good: 90.000000", "delta # , Good: #")]
    [InlineData("handle 0x1F3A ok", "handle # ok")]
    [InlineData("[200::Station-A-TOP] done", "[#::Station-A-TOP] done")]
    [InlineData("Station-A-TOP", "Station-A-TOP")]
    public void NormalizesNumbers(string message, string expected) => Assert.Equal(expected, MessageGrouper.Normalize(message));

    [Fact]
    public void GroupsSimilarMessages()
    {
        var lines = new[]
        {
            Line("2026-10-26 10:00:00.000001 ERROR [1-2] Line 359 - a.cpp::match(): Too few features. Features = 10"),
            Line("2026-10-26 10:00:00.000002 DEBUG [1-2] Line 5 - b.cpp::run(): End run"),
            Line("2026-10-26 10:00:00.000003 ERROR [3-4] Line 359 - a.cpp::match(): Too few features. Features = 7"),
            Line("2026-10-26 10:00:00.000004 ERROR [3-4] Line 359 - a.cpp::match(): Too few features. Features = 12"),
            LogLine.Separator("log rotated"),
        };
        var groups = MessageGrouper.Group(lines, lines.Length);

        Assert.Equal(2, groups.Count);
        Assert.Equal(3, groups[0].Count);
        Assert.Equal("Too few features. Features = #", groups[0].Template);
        Assert.Equal(LogLevel.Error, groups[0].Level);
        Assert.Equal("a.cpp::match", groups[0].Source);
        Assert.Same(lines[0], groups[0].First);
        Assert.Same(lines[3], groups[0].Last);
    }

    [Fact]
    public void TemplateRegexMatchesTheMessages()
    {
        var matcher = TextMatcher.Create(MessageGrouper.ToRegex("Position of value: # (max #)"), isRegex: true, matchCase: true, wholeWord: false)!;
        Assert.True(matcher.IsMatch("x Position of value: 86.393059 (max -10) y"));
        Assert.False(matcher.IsMatch("Position of value: abc (max 1)"));
    }

    // ---------------------------------------------------------------- go to time

    [Fact]
    public void TimeOfDayResolvesWithinTheLog()
    {
        var first = new DateTime(2026, 10, 25, 22, 0, 0);
        var last = new DateTime(2026, 10, 26, 10, 0, 0);

        Assert.True(TimeText.TryResolve("09:30", first, last, out var t1));
        Assert.Equal(new DateTime(2026, 10, 26, 9, 30, 0), t1);

        // 23:15 has not come yet today: it is yesterday's.
        Assert.True(TimeText.TryResolve("23:15", first, last, out var t2));
        Assert.Equal(new DateTime(2026, 10, 25, 23, 15, 0), t2);

        Assert.True(TimeText.TryResolve("2026-10-20 08:00", first, last, out var t3));
        Assert.Equal(new DateTime(2026, 10, 20, 8, 0, 0), t3);

        Assert.False(TimeText.TryResolve("soon", first, last, out _));
    }

    [Fact]
    public void RelativeTimesCountBackFromTheLastLine()
    {
        var first = new DateTime(2026, 10, 25, 22, 0, 0);
        var last = new DateTime(2026, 10, 26, 10, 0, 0);

        Assert.True(TimeText.TryResolve("-5m", first, last, out var t1));
        Assert.Equal(new DateTime(2026, 10, 26, 9, 55, 0), t1);
        Assert.True(TimeText.TryResolve("-1h30m", first, last, out var t2));
        Assert.Equal(new DateTime(2026, 10, 26, 8, 30, 0), t2);
        Assert.True(TimeText.TryResolve(" - 45s ", first, last, out var t3));
        Assert.Equal(new DateTime(2026, 10, 26, 9, 59, 15), t3);
        Assert.True(TimeText.TryResolve("-10min", first, last, out var t4));
        Assert.Equal(new DateTime(2026, 10, 26, 9, 50, 0), t4);

        Assert.False(TimeText.TryParseAgo("-", out _));
        Assert.False(TimeText.TryParseAgo("5m", out _));
        Assert.False(TimeText.TryParseAgo("-5x", out _));
    }

    // ---------------------------------------------------------------- ping

    [Fact]
    public void ReachabilityNeedsOneAnswerToBeOnlineAndTwoMissesToBeOffline()
    {
        var r = new Reachability();
        var t = new DateTime(2026, 12, 21, 10, 0, 0);
        Assert.Null(r.IsReachable);
        Assert.Contains("Checking", r.Describe());

        Assert.True(r.Report(3, t));
        Assert.True(r.IsReachable);
        Assert.Equal("Answers ping (3 ms)", r.Describe());

        // One lost packet does not count; the second in a row does.
        Assert.False(r.Report(null, t.AddSeconds(5)));
        Assert.True(r.IsReachable);
        Assert.True(r.Report(null, t.AddSeconds(10)));
        Assert.False(r.IsReachable);
        Assert.Equal("Does not answer ping (last answer at 10:00:00)", r.Describe());

        // Back at the first answer.
        Assert.True(r.Report(0, t.AddSeconds(15)));
        Assert.Equal("Answers ping (<1 ms)", r.Describe());
    }

    [Fact]
    public void ReachabilityOfADeviceThatNeverAnsweredIsKnownAtOnce()
    {
        var r = new Reachability();
        r.Report(null, DateTime.Now);
        Assert.False(r.IsReachable);
        Assert.Equal("Does not answer ping", r.Describe());

        r.Reset();
        Assert.Null(r.IsReachable);
    }

    // ---------------------------------------------------------------- what's new

    [Fact]
    public void WhatsNewShowsOnlyTheVersionsSinceTheLastRun()
    {
        var newest = WhatsNew.Entries[0].Version;
        var older = WhatsNew.Entries[1].Version;

        // Updated from the version just before the newest: only the newest one's news.
        var one = WhatsNew.Between(older, newest);
        Assert.Equal([newest], one.Select(e => e.Version));

        // Version that ran before not known: everything up to now, newest first, at most MaxVersions.
        var all = WhatsNew.Between(null, newest);
        Assert.Equal(newest, all[0].Version);
        Assert.True(all.Count <= WhatsNew.MaxVersions);

        // Nothing new: same version, or an older app than the news.
        Assert.Empty(WhatsNew.Between(newest, newest));
        Assert.DoesNotContain(WhatsNew.Between(null, older), e => e.Version > older);
    }

    [Fact]
    public void WhatsNewEntriesAreNewestFirstAndNotEmpty()
    {
        for (int i = 1; i < WhatsNew.Entries.Count; i++)
            Assert.True(WhatsNew.Entries[i - 1].Version > WhatsNew.Entries[i].Version);
        Assert.All(WhatsNew.Entries, e => Assert.NotEmpty(e.Items));
    }

    [Fact]
    public void FirstStartIsToldApartFromAnUpdate()
    {
        string path = Path.Combine(Path.GetTempPath(), $"cutetail-test-{Guid.NewGuid():N}.json");
        try
        {
            var fresh = SettingsStore.Load(path);
            Assert.True(fresh.IsFirstStart);

            fresh.LastRunVersion = "1.2.1";
            SettingsStore.Save(fresh, path);
            var again = SettingsStore.Load(path);
            Assert.False(again.IsFirstStart);
            Assert.Equal("1.2.1", again.LastRunVersion);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void FindsFirstLineAtOrAfter()
    {
        var lines = new[]
        {
            Line("2026-10-26 10:00:00.000000 DEBUG [1-2] Line 1 - a.cpp::f(): a"),
            Line("2026-10-26 10:00:05.000000 DEBUG [1-2] Line 1 - a.cpp::f(): b"),
            Line("2026-10-26 10:00:09.000000 DEBUG [1-2] Line 1 - a.cpp::f(): c"),
        };
        Assert.Equal(1, TimeText.FindFirstAtOrAfter(lines, new DateTime(2026, 10, 26, 10, 0, 3)));
        Assert.Equal(-1, TimeText.FindFirstAtOrAfter(lines, new DateTime(2026, 10, 26, 11, 0, 0)));
    }

    // ---------------------------------------------------------------- alerts

    [Fact]
    public void AlertRulesMatchPatternAndLevel()
    {
        var matcher = new AlertMatcher(
        [
            new AlertRule { Pattern = "Exception", MatchCase = true },
            new AlertRule { MinLevel = AlertLevel.ErrorOrAbove, PlaySound = true },
            new AlertRule { Pattern = "", MinLevel = AlertLevel.Any }, // would fire on everything: ignored
        ]);

        var exception = Line("2026-10-26 10:00:00.000000 DEBUG [1-2] Line 1 - a.cpp::f(): NullReferenceException thrown");
        var error = Line("2026-10-26 10:00:00.000000 ERROR [1-2] Line 1 - a.cpp::f(): boom");
        var normal = Line("2026-10-26 10:00:00.000000 DEBUG [1-2] Line 1 - a.cpp::f(): all good");

        Assert.Equal("Exception", matcher.Match(exception)?.Pattern);
        Assert.Equal(AlertLevel.ErrorOrAbove, matcher.Match(error)?.MinLevel);
        Assert.Null(matcher.Match(normal));
        Assert.Null(matcher.Match(LogLine.Separator("Exception")));
    }

    [Fact]
    public void DisabledOrSilentRulesAreIgnored()
    {
        var matcher = new AlertMatcher(
        [
            new AlertRule { Pattern = "x", Enabled = false },
            new AlertRule { Pattern = "x", ShowNotification = false, PlaySound = false },
        ]);
        Assert.True(matcher.IsEmpty);
    }

    // ---------------------------------------------------------------- device folders

    [Theory]
    [InlineData("PC-10.0.0.5", "10.0.0.5", "PC")]
    [InlineData("line2_192.168.1.20", "192.168.1.20", "line2")]
    [InlineData("10.0.0.5", "10.0.0.5", "")]
    [InlineData("Service", null, "")]
    [InlineData("PC-10.0.0.999", null, "")]
    [InlineData("build-1.2.3.4.5", null, "")]
    public void DeviceFolderAddress(string folder, string? address, string prefix)
    {
        Assert.Equal(address, DeviceFolders.AddressOf(folder));
        Assert.Equal(prefix, DeviceFolders.PrefixOf(folder));
    }

    [Fact]
    public void DeviceDisplayName()
    {
        Assert.Equal("10.0.0.5", DeviceFolders.DisplayName(@"C:\Logs\PC-10.0.0.5\app.log"));
        Assert.Equal("Service", DeviceFolders.DisplayName(@"C:\Logs\Service\service.log"));
    }

    // ---------------------------------------------------------------- device filter (timeline)

    [Fact]
    public void DeviceFilterIncludesAndHides()
    {
        var a = Line("2026-10-26 10:00:00.000000 DEBUG [1-2] Line 1 - a.cpp::f(): a");
        a.Origin = "10.0.0.31";
        var b = Line("2026-10-26 10:00:00.000000 DEBUG [1-2] Line 1 - a.cpp::f(): b");
        b.Origin = "10.0.0.29";

        var only31 = CompiledFilter.Create(new FilterSpec { Device = "0.31" });
        Assert.True(only31.IsMatch(a));
        Assert.False(only31.IsMatch(b));

        var hide31 = CompiledFilter.Create(new FilterSpec { Device = "-0.31" });
        Assert.False(hide31.IsMatch(a));
        Assert.True(hide31.IsMatch(b));

        var rotated = LogLine.Separator("log rotated");
        rotated.Origin = "10.0.0.31";
        Assert.False(hide31.IsMatch(rotated));
    }
}
