using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using Avalonia.Collections;
using ITDSWrapper.Core;
using ITDSWrapper.Mods;
using ReactiveUI;

namespace ITDSWrapper.ViewModels.Components;

public class ModsMenuPageViewModel : MenuPageViewModel
{
    private readonly Settings _settings;

    public AvaloniaList<ModListEntry> ModList { get; } = [];
    public bool ModListEmpty => ModList.Count <= 0;

    public ICommand RefreshModMenuCommand { get; }
    public ICommand ApplyModChangesCommand { get; }
    public required ICommand OpenModsFolderCommand { get; init; }
    public required Action<List<string>> ApplyModChanges { get; init; }

    public ModsMenuPageViewModel(Settings settings)
    {
        _settings = settings;
        RefreshModMenuCommand = ReactiveCommand.Create(RefreshModMenu);
        ApplyModChangesCommand = ReactiveCommand.Create(() =>
            ApplyModChanges?.Invoke([.. ModList.Where(m => m.Enabled).Select(m => m.ModFile)]));
        RefreshModMenu();
    }

    private void RefreshModMenu()
    {
        ModList.Clear();
        List<ModListEntry> entries =
        [
            .. ModHandler.GetAvailableMods()
                .Select(manifest => new ModListEntry
                {
                    ModManifest = manifest.Value,
                    Enabled = _settings.AppliedMods.Contains(manifest.Key),
                    ModFile = manifest.Key,
                }),
        ];
        entries = [.. entries.OrderByDescending(e => e.IsCompatible).ThenBy(e => e.NameString, StringComparer.Ordinal)];
        ModList.AddRange(entries);

        this.RaisePropertyChanged(nameof(ModListEmpty));
    }
}
