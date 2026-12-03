using LogFlowStudio.Core;

namespace LogFlowStudio.Tests;

public class ParserTests
{
    private const string Sample =
        "2026-10-26 09:59:59.762166 DEBUG [10-31584] Line 92 - Pipeline.cpp::run(): End Pipeline::run";

    [Fact]
    public void ParsesSourceLocationLine()
    {
        var line = new LogLineParser().Parse(Sample);

        Assert.Equal(LineKind.Normal, line.Kind);
        Assert.Equal(LogLevel.Debug, line.Level);
        Assert.Equal(new DateTime(2026, 10, 26, 9, 59, 59).AddTicks(7621660), line.Timestamp);
        Assert.Equal("2026-10-26 09:59:59.762166", line.TimeText);
        Assert.Equal("10-31584", line.ThreadText);
        Assert.Equal("92", line.SourceLineText);
        Assert.Equal("Pipeline.cpp", line.SourceText);
        Assert.Equal("run", line.FunctionText);
        Assert.Equal("End Pipeline::run", line.MessageText);
    }

    [Theory]
    [InlineData("2026-10-19 14:13:38.955827 WARNING [17-8955] Line 263 - ModuleCheck.cpp::check(): Region not configured", LogLevel.Warning)]
    [InlineData("2026-10-19 14:06:26.959252 ERROR [16-8948] Line 359 - ModuleMatch.cpp::match(): Too few features. Features = 10", LogLevel.Error)]
    [InlineData("2026-10-19 14:13:38.943504 INFO [13-8939] Line 819 - Detector.cpp::DetectAndCompute(): Found points: 959", LogLevel.Info)]
    public void ParsesLevels(string raw, LogLevel expected)
    {
        Assert.Equal(expected, new LogLineParser().Parse(raw).Level);
    }

    [Fact]
    public void ParsesLog4NetLine()
    {
        var line = new LogLineParser().Parse(
            "2025-11-12 14:33:41,697 [6] INFO  UploadService.OnStart - WorkingDir=C:\\Logs");

        Assert.Equal(LogLevel.Info, line.Level);
        Assert.Equal("6", line.ThreadText);
        Assert.Equal("UploadService", line.SourceText);
        Assert.Equal("OnStart", line.FunctionText);
        Assert.Equal("WorkingDir=C:\\Logs", line.MessageText);
        Assert.Equal(new DateTime(2025, 11, 12, 14, 33, 41, 697), line.Timestamp);
    }

    [Fact]
    public void ContinuationInheritsLevelAndTime()
    {
        var parser = new LogLineParser();
        var first = parser.Parse("2026-10-19 14:06:26.959252 ERROR [16-8948] Line 359 - a.cpp::match(): boom");
        var cont = parser.Parse("   at some.stack.frame()");

        Assert.Equal(LineKind.Continuation, cont.Kind);
        Assert.Equal(LogLevel.Error, cont.Level);
        Assert.Equal(first.TimestampTicks, cont.TimestampTicks);
        Assert.Equal("   at some.stack.frame()", cont.MessageText);
    }

    [Fact]
    public void FindsLevelWordWithoutTimestamp()
    {
        var line = new LogLineParser().Parse("[WARN] disk almost full");
        Assert.Equal(LogLevel.Warning, line.Level);
        Assert.Equal(LineKind.Normal, line.Kind);
    }

    [Fact]
    public void FunctionWithEmptyMessage()
    {
        var line = new LogLineParser().Parse("2026-10-26 09:59:59.762166 DEBUG [1-2] Line 5 - x.cpp::go():");
        Assert.Equal("go", line.FunctionText);
        Assert.Equal("", line.MessageText);
    }

    [Theory]
    [InlineData("2026-13-01 10:00:00 INFO x")]
    [InlineData("hello world")]
    [InlineData("")]
    public void RejectsBadTimestamps(string raw)
    {
        Assert.False(LogLineParser.TryParseTimestamp(raw, out _, out _));
    }

    [Fact]
    public void ExpandsTabs()
    {
        var line = new LogLineParser().Parse("a\tb");
        Assert.Equal("a    b", line.Raw);
    }
}
