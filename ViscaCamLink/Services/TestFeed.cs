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
}
#endif
