namespace ViscaCamLink.ViewModels;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

using Microsoft.Extensions.Logging;

using ViscaCamLink.Infrastructure.Abstractions;
using ViscaCamLink.Repositories.HotKeys;
using ViscaCamLink.Repositories.Presets;
using ViscaCamLink.Resources;
using ViscaCamLink.Services;
using ViscaCamLink.Visca.Types;

public class PresetsViewModel : ViewModelBase, IDisposable
{
    private static readonly TimeSpan MemoryInfoDuration = TimeSpan.FromSeconds(2);

    // Grid cell order (left to right, top to bottom) mapped to preset indexes 1-9.
    private static readonly int[] NumpadLayoutPositions = [7, 8, 9, 4, 5, 6, 1, 2, 3];
    private static readonly int[] SequentialLayoutPositions = [1, 2, 3, 4, 5, 6, 7, 8, 9];

    private readonly IPresetService _presetService;
    private readonly ISettingsService _settings;
    private readonly IHotKeyService _hotKeyService;
    private readonly IDialogService _dialogService;
    private readonly ConnectionViewModel _connection;
    private readonly ILogger<PresetsViewModel> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly Command _groupAddCommand;

    private bool _isSettingMemory;
    private string _memoryInfo = string.Empty;
    private bool _isMemoryInfoVisible;
    private int _renamingSlotIndex = -1;
    private string _renamingText = string.Empty;
    private bool _useNumpadLayout;
    private bool _usePresetGroups;
    private string _renamingGroupText = string.Empty;
    private int _lastRecalledPresetSlot = -1;
    private PresetIndicatorState _presetIndicatorState = PresetIndicatorState.None;
    private readonly Command _memorySetCommand;
    private CancellationTokenSource? _memoryInfoCancellation;
    private int _memoryInfoVersion;

    public PresetsViewModel(
        IPresetService presetService,
        ISettingsService settings,
        IHotKeyService hotKeyService,
        IDialogService dialogService,
        ConnectionViewModel connection,
        ILogger<PresetsViewModel> logger,
        TimeProvider timeProvider)
    {
        _presetService = presetService;
        _settings = settings;
        _hotKeyService = hotKeyService;
        _dialogService = dialogService;
        _connection = connection;
        _logger = logger;
        _timeProvider = timeProvider;

        _useNumpadLayout = _settings.UseNumpadLayout;
        _usePresetGroups = _settings.UsePresetGroups;

        _presetService.PresetsChanged += OnPresetsChanged;
        _presetService.GroupsChanged += OnGroupsChanged;
        _connection.PropertyChanged += OnConnectionPropertyChanged;

        Presets = new ObservableCollection<PresetItemViewModel>(
            _presetService.Presets.Select(preset => new PresetItemViewModel(preset.SlotIndex, preset.Name)));
        GridPresets = BuildGridPresets();
        PresetGroups = BuildPresetGroups();

        MemoryRenameCommand = new Command(ExecuteMemoryRename);
        MemoryRenameConfirmCommand = new Command(ExecuteMemoryRenameConfirm);
        MemoryRenameCancelCommand = new Command(ExecuteMemoryRenameCancel);
        _memorySetCommand = new Command(ExecuteMemorySet, () => _connection.ConnectionStatus == ConnectionStatus.Ok);
        MemorySetCommand = _memorySetCommand;
        MemoryCommand = new Command(ExecuteMemorySetOrRecall);
        GroupSwitchCommand = new Command(ExecuteGroupSwitch);
        _groupAddCommand = new Command(ExecuteGroupAdd, () => CanAddGroup);
        GroupAddCommand = _groupAddCommand;
        GroupRemoveCommand = new Command(ExecuteGroupRemove);
        GroupRenameCommand = new Command(ExecuteGroupRename);
        GroupRenameConfirmCommand = new Command(ExecuteGroupRenameConfirm);
        GroupRenameCancelCommand = new Command(ExecuteGroupRenameCancel);

        _hotKeyService.RegisterActions(CreateHotKeyActions());
    }

    public ICommand MemoryRenameCommand { get; }

    public ICommand MemoryRenameConfirmCommand { get; }

    public ICommand MemoryRenameCancelCommand { get; }

    public ICommand MemorySetCommand { get; }

    public ICommand MemoryCommand { get; }

    public ICommand GroupSwitchCommand { get; }

    public ICommand GroupAddCommand { get; }

    public ICommand GroupRemoveCommand { get; }

    public ICommand GroupRenameCommand { get; }

    public ICommand GroupRenameConfirmCommand { get; }

    public ICommand GroupRenameCancelCommand { get; }

    public ObservableCollection<PresetItemViewModel> Presets { get; }

    public ObservableCollection<PresetItemViewModel> GridPresets { get; private set; }

    // Preset 0 has its own dedicated button. Null when the active group has no presets,
    // so the view binds to this property instead of indexing into Presets.
    public PresetItemViewModel? DedicatedPreset => Presets.Count > 0 ? Presets[0] : null;

    public ObservableCollection<PresetGroupViewModel> PresetGroups { get; private set; }

    public bool HasMultipleGroups => PresetGroups.Count > 1;

    public bool CanAddGroup => _presetService.CanAddGroup;

    public bool IsSettingMemory
    {
        get => _isSettingMemory;
        set
        {
            _isSettingMemory = value;

            NotifyPropertyChanged();
        }
    }

    public string MemoryInfo
    {
        get => _memoryInfo;
        set
        {
            _memoryInfo = value;
            IsMemoryInfoVisible = !string.IsNullOrEmpty(value);

            NotifyPropertyChanged();
        }
    }

    public bool IsMemoryInfoVisible
    {
        get => _isMemoryInfoVisible;
        private set
        {
            _isMemoryInfoVisible = value;

            NotifyPropertyChanged();
        }
    }

    public int RenamingSlotIndex
    {
        get => _renamingSlotIndex;
        set
        {
            _renamingSlotIndex = value;

            NotifyPropertyChanged();
        }
    }

    public string RenamingText
    {
        get => _renamingText;
        set
        {
            _renamingText = value;

            NotifyPropertyChanged();
        }
    }

    public bool UseNumpadLayout
    {
        get => _useNumpadLayout;
        set
        {
            if (_useNumpadLayout == value)
            {
                return;
            }

            _useNumpadLayout = value;
            GridPresets = BuildGridPresets();

            NotifyPropertyChanged();
            NotifyPropertyChanged(nameof(GridPresets));
        }
    }

    public bool UsePresetGroups
    {
        get => _usePresetGroups;
        set
        {
            if (_usePresetGroups == value)
            {
                return;
            }

            _usePresetGroups = value;

            NotifyPropertyChanged();
        }
    }

    public string RenamingGroupText
    {
        get => _renamingGroupText;
        set
        {
            _renamingGroupText = value;

            NotifyPropertyChanged();
        }
    }

    public int LastRecalledPresetSlot
    {
        get => _lastRecalledPresetSlot;
        private set
        {
            _lastRecalledPresetSlot = value;

            NotifyPropertyChanged();
        }
    }

    public PresetIndicatorState PresetIndicatorState
    {
        get => _presetIndicatorState;
        private set
        {
            _presetIndicatorState = value;

            NotifyPropertyChanged();
        }
    }

    public void NotifyMovementStarted()
    {
        if (PresetIndicatorState == PresetIndicatorState.Active)
        {
            PresetIndicatorState = PresetIndicatorState.Moved;
        }
    }

    public void ClearPresetIndicator()
    {
        LastRecalledPresetSlot = -1;
        PresetIndicatorState = PresetIndicatorState.None;
    }

    public void OnLanguageChanged()
    {
        if (IsSettingMemory)
        {
            CancelMemoryInfoTimer();
            MemoryInfo = Strings.Presets_ChooseSlot;
        }
    }

    public void CancelEditMode()
    {
        if (IsSettingMemory)
        {
            IsSettingMemory = false;
            CancelMemoryInfoTimer();
            MemoryInfo = string.Empty;
        }

        if (RenamingSlotIndex >= 0)
        {
            RenamingSlotIndex = -1;
            RenamingText = string.Empty;
        }

        ExecuteGroupRenameCancel();
    }

    public void RefreshLayout()
    {
        if (_useNumpadLayout != _settings.UseNumpadLayout)
        {
            UseNumpadLayout = _settings.UseNumpadLayout;
        }

        if (_usePresetGroups != _settings.UsePresetGroups)
        {
            UsePresetGroups = _settings.UsePresetGroups;
        }
    }

    private void OnConnectionPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName == nameof(ConnectionViewModel.ConnectionStatus))
        {
            if (_connection.ConnectionStatus != ConnectionStatus.Ok && IsSettingMemory)
            {
                IsSettingMemory = false;
                CancelMemoryInfoTimer();
                MemoryInfo = string.Empty;
            }

            _memorySetCommand.Invalidate();
        }

        if (eventArgs.PropertyName is nameof(ConnectionViewModel.ConnectionStatus) or nameof(ConnectionViewModel.PowerStatus))
        {
            var isConnectedAndOn = _connection.ConnectionStatus == ConnectionStatus.Ok
                                   && _connection.PowerStatus == PowerStatus.On;

            if (!isConnectedAndOn)
            {
                ClearPresetIndicator();
            }
        }
    }

    private void OnPresetsChanged()
    {
        Presets.Clear();

        foreach (var preset in _presetService.Presets)
        {
            Presets.Add(new PresetItemViewModel(preset.SlotIndex, preset.Name));
        }

        GridPresets = BuildGridPresets();

        NotifyPropertyChanged(nameof(DedicatedPreset));
        NotifyPropertyChanged(nameof(GridPresets));
    }

    private void OnGroupsChanged()
    {
        PresetGroups = BuildPresetGroups();

        NotifyPropertyChanged(nameof(PresetGroups));
        NotifyPropertyChanged(nameof(HasMultipleGroups));
        NotifyPropertyChanged(nameof(CanAddGroup));
        _groupAddCommand.Invalidate();
    }

    private ObservableCollection<PresetGroupViewModel> BuildPresetGroups()
    {
        return new ObservableCollection<PresetGroupViewModel>(
            _presetService.Groups.Select(group =>
                new PresetGroupViewModel(group.Id, group.Name, group.Id == _presetService.ActiveGroupId)));
    }

    private ObservableCollection<PresetItemViewModel> BuildGridPresets()
    {
        // Preset 0 has its own dedicated button; the grid shows presets 1-9.
        if (Presets.Count < PresetLayout.PresetsPerGroup)
        {
            return new ObservableCollection<PresetItemViewModel>(Presets.Skip(1));
        }

        var positions = _useNumpadLayout ? NumpadLayoutPositions : SequentialLayoutPositions;

        return new ObservableCollection<PresetItemViewModel>(
            positions.Select(position => Presets[position]));
    }

    private void ExecuteGroupSwitch(object? parameter)
    {
        if (parameter is not Guid groupId)
        {
            return;
        }

        _presetService.SwitchGroup(groupId);

        foreach (var group in PresetGroups)
        {
            group.IsActive = group.Id == groupId;
        }
    }

    private void ExecuteGroupAdd()
    {
        if (!_presetService.CanAddGroup)
        {
            return;
        }

        var groupCount = _presetService.Groups.Count;
        var groupNumber = _presetService.Groups.Count + 1;

        _presetService.AddGroup(string.Format(
            CultureInfo.CurrentCulture,
            CompositeFormat.Parse(Strings.PresetGroup_NewName),
            groupNumber));

        if (_presetService.Groups.Count <= groupCount)
        {
            return;
        }

        var newGroup = _presetService.Groups[^1];

        _presetService.SwitchGroup(newGroup.Id);

        foreach (var group in PresetGroups)
        {
            group.IsActive = group.Id == newGroup.Id;
        }
    }

    private void ExecuteGroupRemove(object? parameter)
    {
        var groupId = parameter as Guid? ?? _presetService.ActiveGroupId;
        var group = _presetService.Groups.FirstOrDefault(candidate => candidate.Id == groupId);

        if (group is null || _presetService.Groups.Count <= 1)
        {
            return;
        }

        var message = string.Format(
            CultureInfo.CurrentCulture,
            CompositeFormat.Parse(Strings.PresetGroup_RemoveConfirm),
            group.Name);

        if (!_dialogService.ShowConfirmation(message, Strings.PresetGroup_Remove))
        {
            return;
        }

        _presetService.RemoveGroup(groupId);
    }

    private void ExecuteGroupRename(object? parameter)
    {
        if (parameter is not Guid groupId)
        {
            return;
        }

        var group = PresetGroups.FirstOrDefault(candidate => candidate.Id == groupId);

        if (group is null)
        {
            return;
        }

        RenamingGroupText = group.Name;
        group.IsRenaming = true;
    }

    private void ExecuteGroupRenameConfirm()
    {
        var group = PresetGroups.FirstOrDefault(candidate => candidate.IsRenaming);

        if (group is null)
        {
            return;
        }

        var name = string.IsNullOrWhiteSpace(RenamingGroupText)
            ? group.Name
            : RenamingGroupText.Trim();

        _presetService.RenameGroup(group.Id, name);

        group.Name = name;
        group.IsRenaming = false;
        RenamingGroupText = string.Empty;
    }

    private void ExecuteGroupRenameCancel()
    {
        var group = PresetGroups.FirstOrDefault(candidate => candidate.IsRenaming);
        group?.IsRenaming = false;
        RenamingGroupText = string.Empty;
    }

    private void ExecuteMemorySet()
    {
        CancelMemoryInfoTimer();
        IsSettingMemory = !IsSettingMemory;
        MemoryInfo = IsSettingMemory ? Strings.Presets_ChooseSlot : string.Empty;
    }

    private void ExecuteMemorySetOrRecall(object? parameter) =>
        _ = RunSafeAsync(async () =>
        {
            if (parameter is int slotNumber)
            {
                await MemorySetOrRecallAsync((byte)slotNumber);
            }
            else if (parameter is string slotText && byte.TryParse(slotText, out var slot))
            {
                await MemorySetOrRecallAsync(slot);
            }
        }, _logger, nameof(ExecuteMemorySetOrRecall));

    private void ExecuteMemoryRename(object? parameter)
    {
        int slotIndex;

        if (parameter is int slotNumber)
        {
            slotIndex = slotNumber;
        }
        else if (parameter is string slotText && int.TryParse(slotText, out var parsedSlot))
        {
            slotIndex = parsedSlot;
        }
        else
        {
            return;
        }

        RenamingText = _presetService.GetPresetName(slotIndex);
        RenamingSlotIndex = slotIndex;
    }

    private void ExecuteMemoryRenameConfirm()
    {
        if (RenamingSlotIndex < 0)
        {
            return;
        }

        var name = string.IsNullOrWhiteSpace(RenamingText)
            ? RenamingSlotIndex.ToString(CultureInfo.CurrentCulture)
            : RenamingText.Trim();

        _presetService.RenamePreset(RenamingSlotIndex, name);

        RenamingSlotIndex = -1;
        RenamingText = string.Empty;
    }

    private void ExecuteMemoryRenameCancel()
    {
        RenamingSlotIndex = -1;
        RenamingText = string.Empty;
    }

    private IEnumerable<HotKeyActionRegistration> CreateHotKeyActions()
    {
        foreach (var action in HotKeyDefinitions.PresetActions)
        {
            yield return new HotKeyActionRegistration(action, () => ExecutePresetHotKey(action));
        }

        yield return new HotKeyActionRegistration(HotKeyAction.PresetGroupPrevious, () => SwitchToAdjacentGroup(-1));
        yield return new HotKeyActionRegistration(HotKeyAction.PresetGroupNext, () => SwitchToAdjacentGroup(+1));
    }

    private void SwitchToAdjacentGroup(int direction)
    {
        if (PresetGroups.Count <= 1)
        {
            return;
        }

        var currentIndex = PresetGroups.ToList().FindIndex(group => group.IsActive);

        if (currentIndex < 0)
        {
            return;
        }

        var targetIndex = (currentIndex + direction + PresetGroups.Count) % PresetGroups.Count;

        ExecuteGroupSwitch(PresetGroups[targetIndex].Id);
    }

    private void ExecutePresetHotKey(HotKeyAction action) =>
        _ = RunSafeAsync(async () =>
        {
            if (!HotKeyDefinitions.TryGetPresetPosition(action, out var presetPosition) ||
                presetPosition >= _presetService.Presets.Count)
            {
                return;
            }

            await MemorySetOrRecallAsync((byte)_presetService.Presets[presetPosition].SlotIndex);
        }, _logger, nameof(ExecutePresetHotKey));

    private async Task MemorySetOrRecallAsync(byte slot)
    {
        if (IsSettingMemory)
        {
            var succeeded = await TryCameraOperation(_presetService.SetMemoryAsync(slot));

            IsSettingMemory = false;
            await ShowMemoryInfoAsync(succeeded ? Strings.Common_Saved : Strings.Presets_SaveFailed);
        }
        else
        {
            // Update the indicator immediately on the UI thread before awaiting the camera.
            LastRecalledPresetSlot = slot;
            PresetIndicatorState = PresetIndicatorState.Active;

            await TryCameraOperation(_presetService.RecallMemoryAsync(slot));
        }
    }

    public void Dispose()
    {
        CancelMemoryInfoTimer();
        _presetService.PresetsChanged -= OnPresetsChanged;
        _presetService.GroupsChanged -= OnGroupsChanged;
        _connection.PropertyChanged -= OnConnectionPropertyChanged;
        GC.SuppressFinalize(this);
    }

    private async Task ShowMemoryInfoAsync(string message)
    {
        var version = Interlocked.Increment(ref _memoryInfoVersion);
        var cancellation = new CancellationTokenSource();
        var previousCancellation = Interlocked.Exchange(ref _memoryInfoCancellation, cancellation);
        previousCancellation?.Cancel();
        previousCancellation?.Dispose();

        MemoryInfo = message;

        try
        {
            await Task.Delay(MemoryInfoDuration, _timeProvider, cancellation.Token);

            if (version == Volatile.Read(ref _memoryInfoVersion))
            {
                MemoryInfo = string.Empty;
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        finally
        {
            if (Interlocked.CompareExchange(ref _memoryInfoCancellation, null, cancellation) == cancellation)
            {
                cancellation.Dispose();
            }
        }
    }

    private void CancelMemoryInfoTimer()
    {
        Interlocked.Increment(ref _memoryInfoVersion);

        var cancellation = Interlocked.Exchange(ref _memoryInfoCancellation, null);
        cancellation?.Cancel();
        cancellation?.Dispose();
    }
}
