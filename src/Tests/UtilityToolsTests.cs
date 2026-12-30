using System.Globalization;
using JiraGitHubMcp.Tools;
using Xunit;

namespace JiraGitHubMcp.Tests;

public sealed class UtilityToolsTests
{
    [Fact]
    public void get_current_time_ReturnsCurrentUtcTimeInIsoFormat()
    {
        var before = DateTimeOffset.UtcNow;
        var result = UtilityTools.GetCurrentTime();
        var after = DateTimeOffset.UtcNow;

        var time = DateTimeOffset.ParseExact(
            result, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        Assert.Equal(TimeSpan.Zero, time.Offset);
        Assert.InRange(time, before, after);
    }
}
