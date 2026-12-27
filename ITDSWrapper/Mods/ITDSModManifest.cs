using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace ITDSWrapper.Mods;

// ReSharper disable once InconsistentNaming
public class ITDSModManifest
{
    public int FileFormat { get; set; } = 1;
    public string Name { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string Tag { get; set; } = "Misc";
    public string Version { get; set; } = "1.0";
    public string GameVersion { get; set; } = string.Empty;
    public List<ModFolder> Folders { get; set; } = [];
    public List<ModFile> Files { get; set; } = [];
    public List<Arm9PatchData> Arm9Patches { get; set; } = [];
    public List<Arm9PatchFile> Arm9PatchFiles { get; set; } = [];
    
    public ModTag GetTag() => !string.IsNullOrWhiteSpace(Tag) ? Enum.Parse<ModTag>(Tag, true) : ModTag.Misc;
}

[SuppressMessage("ReSharper", "UnusedMember.Global")]
public enum ModTag
{
    Misc,
    QualityOfLife,
    TexturePack,
    ModelsPack,
    AudioPack,
    Combat,
    Locations,
    // ReSharper disable once InconsistentNaming
    NPCs,
    Quests,
    NewStory,
    EquipmentAndItems,
    Localisation,
    Gameplay
}

public record ModFolder(string Path, string RomPath);
public record ModFile(string Path, string RomPath);
public record Arm9PatchData(uint Address, string Data);
public record Arm9PatchFile(uint Address, string Path);