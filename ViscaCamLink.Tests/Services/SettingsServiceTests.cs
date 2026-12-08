namespace ViscaCamLink.Tests.Services;

using System;
using System.Collections.Generic;
using System.IO;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;

using ViscaCamLink.Infrastructure.Localization;
using ViscaCamLink.Infrastructure.Theming;
using ViscaCamLink.Repositories.AppSettings;
using ViscaCamLink.Services;

using Xunit;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly string _rootDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly string _settingsFilePath;
    private readonly AppSettings _settings = new();
    private readonly List<Language> _appliedLanguages = [];
    private readonly List<Theme> _appliedThemes = [];
    private readonly List<LogLevel> _appliedLogLevels = [];
    private readonly SettingsService _settingsService;

    public SettingsServiceTests()
    {
        _settingsFilePath = Path.Combine(_rootDirectory, "settings.json");

        var repository = new AppSettingsRepository(_settingsFilePath, Path.Combine(_rootDirectory, "legacy"), NullLogger<AppSettingsRepository>.Instance);

        _settingsService = new SettingsService(_settings, repository, _appliedLanguages.Add, _appliedThemes.Add, _appliedLogLevels.Add, NullLogger<SettingsService>.Instance);
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootDirectory))
        {
            Directory.Delete(_rootDirectory, recursive: true);
        }
    }

    [Fact]
    public void AddCameraProfile_Success()
    {
        var profile = CreateProfile("Cam A");

        _settingsService.AddCameraProfile(profile);

        _settingsService.CameraProfiles.ShouldHaveSingleItem().ShouldBeSameAs(profile);
        _settingsService.ActiveCameraProfileId.ShouldBe(profile.Id);
        File.Exists(_settingsFilePath).ShouldBeTrue();
    }

    [Fact]
    public void AddCameraProfile_WhenAnotherProfileIsActive_KeepsActiveProfile()
    {
        var first = CreateProfile("Cam A");
        var second = CreateProfile("Cam B");

        _settingsService.AddCameraProfile(first);
        _settingsService.AddCameraProfile(second);

        _settingsService.ActiveCameraProfileId.ShouldBe(first.Id);
    }

    [Fact]
    public void AddCameraProfile_WhenIdAlreadyExists_ThrowsInvalidOperationException()
    {
        var profile = CreateProfile("Cam A");

        _settingsService.AddCameraProfile(profile);

        void act() => _settingsService.AddCameraProfile(profile);

        Should.Throw<InvalidOperationException>(act);
    }

    [Fact]
    public void RemoveCameraProfile_Success()
    {
        var first = CreateProfile("Cam A");
        var second = CreateProfile("Cam B");

        _settingsService.AddCameraProfile(first);
        _settingsService.AddCameraProfile(second);

        _settingsService.RemoveCameraProfile(first.Id);

        _settingsService.CameraProfiles.ShouldHaveSingleItem().ShouldBeSameAs(second);
        _settingsService.ActiveCameraProfileId.ShouldBe(second.Id);
    }

    [Fact]
    public void RemoveCameraProfile_WhenIdIsUnknown_DoesNothing()
    {
        var profile = CreateProfile("Cam A");

        _settingsService.AddCameraProfile(profile);

        _settingsService.RemoveCameraProfile(Guid.NewGuid());

        _settingsService.CameraProfiles.ShouldHaveSingleItem().ShouldBeSameAs(profile);
    }

    [Fact]
    public void RemoveCameraProfile_WhenLastProfileIsRemoved_SetsActiveToEmpty()
    {
        var profile = CreateProfile("Cam A");

        _settingsService.AddCameraProfile(profile);

        _settingsService.RemoveCameraProfile(profile.Id);

        _settingsService.CameraProfiles.ShouldBeEmpty();
        _settingsService.ActiveCameraProfileId.ShouldBe(Guid.Empty);
    }

    [Fact]
    public void UpdateCameraProfile_Success()
    {
        var profile = CreateProfile("Cam A");

        _settingsService.AddCameraProfile(profile);

        var updatedProfile = new CameraProfile { Id = profile.Id, Name = "Renamed", Ip = "10.0.0.2", Port = 2 };

        _settingsService.UpdateCameraProfile(updatedProfile);

        _settingsService.CameraProfiles.ShouldHaveSingleItem().ShouldBeSameAs(updatedProfile);
    }

    [Fact]
    public void UpdateCameraProfile_WhenIdIsUnknown_DoesNothing()
    {
        var profile = CreateProfile("Cam A");

        _settingsService.AddCameraProfile(profile);

        _settingsService.UpdateCameraProfile(CreateProfile("Unknown"));

        _settingsService.CameraProfiles.ShouldHaveSingleItem().ShouldBeSameAs(profile);
    }

    [Fact]
    public void SetActiveCameraProfile_Success()
    {
        var first = CreateProfile("Cam A");
        var second = CreateProfile("Cam B");

        _settingsService.AddCameraProfile(first);
        _settingsService.AddCameraProfile(second);

        _settingsService.SetActiveCameraProfile(second.Id);

        _settingsService.ActiveCameraProfileId.ShouldBe(second.Id);
    }

    [Fact]
    public void SetActiveCameraProfile_WhenIdIsUnknown_DoesNothing()
    {
        var profile = CreateProfile("Cam A");

        _settingsService.AddCameraProfile(profile);

        _settingsService.SetActiveCameraProfile(Guid.NewGuid());

        _settingsService.ActiveCameraProfileId.ShouldBe(profile.Id);
    }

    [Fact]
    public void ActiveCameraProfile_WhenActiveIdIsUnknown_ReturnsFirstProfile()
    {
        var first = CreateProfile("Cam A");
        var second = CreateProfile("Cam B");

        _settingsService.AddCameraProfile(first);
        _settingsService.AddCameraProfile(second);

        _settings.ActiveCameraProfileId = Guid.NewGuid();

        _settingsService.ActiveCameraProfile.ShouldBeSameAs(first);
    }

    [Fact]
    public void ApplyOptions_Success()
    {
        _settingsService.ApplyOptions(new OptionsSelection(
            Language.German,
            Theme.Dark,
            UseCompactView: false,
            UsePresetGroups: false,
            UseNumpadLayout: false,
            UseGlobalHotKeys: false,
            LogLevel: LogLevel.Debug));

        _settingsService.Language.ShouldBe(Language.German);
        _settingsService.UseNumpadLayout.ShouldBeFalse();
        _settingsService.UseGlobalHotKeys.ShouldBeFalse();
        _settingsService.UsePresetGroups.ShouldBeFalse();
        _settingsService.UseCompactView.ShouldBeFalse();
        _settingsService.Theme.ShouldBe(Theme.Dark);
        _appliedLanguages.ShouldBe([Language.German]);
        _settingsService.LogLevel.ShouldBe(LogLevel.Debug);
        _appliedThemes.ShouldBe([Theme.Dark]);
        _appliedLogLevels.ShouldBe([LogLevel.Debug]);
        File.Exists(_settingsFilePath).ShouldBeTrue();
    }

    [Fact]
    public void ApplyOptions_WhenNothingChanged_DoesNotSaveOrApplyCallbacks()
    {
        _settingsService.ApplyOptions(new OptionsSelection(
            Language.System,
            Theme.System,
            UseCompactView: false,
            UsePresetGroups: true,
            UseNumpadLayout: true,
            UseGlobalHotKeys: false,
            LogLevel: LogLevel.Information));

        _appliedLanguages.ShouldBeEmpty();
        _appliedThemes.ShouldBeEmpty();
        _appliedLogLevels.ShouldBeEmpty();
        File.Exists(_settingsFilePath).ShouldBeFalse();
    }

    [Fact]
    public void DismissHint_Success()
    {
        _settingsService.DismissHint("PresetRename");

        _settingsService.DismissedHints.ShouldBe(["PresetRename"]);
        File.ReadAllText(_settingsFilePath).ShouldContain("PresetRename");
    }

    [Fact]
    public void DismissHint_WhenAlreadyDismissed_DoesNotAddDuplicate()
    {
        _settingsService.DismissHint("PresetRename");
        _settingsService.DismissHint("PresetRename");

        _settingsService.DismissedHints.ShouldHaveSingleItem();
    }

    [Fact]
    public void ResetDismissedHints_Success()
    {
        _settingsService.DismissHint("PresetRename");
        _settingsService.DismissHint("UnknownOldHint");

        _settingsService.ResetDismissedHints();

        _settingsService.DismissedHints.ShouldBeEmpty();
        File.ReadAllText(_settingsFilePath).ShouldNotContain("PresetRename");
    }

    private static CameraProfile CreateProfile(string name)
    {
        return new CameraProfile { Name = name, Ip = "10.0.0.1", Port = 1 };
    }
}
