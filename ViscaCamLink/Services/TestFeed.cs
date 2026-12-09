#if TEST_FEED
namespace ViscaCamLink.Services;

using System;
using System.Linq;
using System.Reflection;

/// <summary>
/// Test builds only (<c>-p:TestFeedUrl=...</c>): the local update feed that replaces GitHub.
/// This file is excluded from release builds, so the test URL never ships.
/// </summary>
internal static class TestFeed
{
    public static string Url { get; } = typeof(TestFeed).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(attribute => attribute.Key == "TestFeedUrl")?.Value
        ?? throw new InvalidOperationException("TestFeedUrl metadata is missing from a TEST_FEED build.");

    /// <summary>The changelog page for a version. Build-Velopack.ps1 writes it into the feed folder.</summary>
    public static string ChangelogUrl(string version) => $"{Url}changelog-{Uri.EscapeDataString(version)}.html";
}
#endif
