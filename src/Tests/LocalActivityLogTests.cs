using JiraGitHubMcp.Services;
using Xunit;

namespace JiraGitHubMcp.Tests;

public sealed class LocalActivityLogTests
{
    [Fact]
    public void PruneLogFiles_RemovesExpiredAndOldestExcessLogsOnly()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"JiraGitHubMcp.Tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);

        try
        {
            var now = DateTime.UtcNow;
            var expiredLog = CreateFile(directory, "Log_expired.txt", now.AddDays(-31));
            var oldLog = CreateFile(directory, "Log_old.txt", now.AddDays(-2));
            var newestErrorLog = CreateFile(directory, "ErrorLog_newest.txt", now.AddDays(-1));
            var unrelatedFile = CreateFile(directory, "notes.txt", now.AddDays(-90));

            var removed = LocalActivityLog.PruneLogFiles(
                directory,
                now,
                TimeSpan.FromDays(30),
                maximumFiles: 1);

            Assert.Equal(2, removed);
            Assert.False(File.Exists(expiredLog));
            Assert.False(File.Exists(oldLog));
            Assert.True(File.Exists(newestErrorLog));
            Assert.True(File.Exists(unrelatedFile));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateFile(string directory, string name, DateTime lastWriteTimeUtc)
    {
        var path = Path.Combine(directory, name);
        File.WriteAllText(path, "test");
        File.SetLastWriteTimeUtc(path, lastWriteTimeUtc);
        return path;
    }
}
