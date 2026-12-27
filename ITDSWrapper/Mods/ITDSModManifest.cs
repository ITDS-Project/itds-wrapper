using System.Collections.Generic;

namespace ITDSWrapper.Mods;

// ReSharper disable once InconsistentNaming
public class ITDSModManifest
{
    public string GameVersion { get; set; } = string.Empty;
    public List<ModFolder> Folders { get; set; } = [];
    public List<ModFile> Files { get; set; } = [];
    public List<Arm9PatchData> Arm9Patches { get; set; } = [];
    public List<Arm9PatchFile> Arm9PatchFiles { get; set; } = [];
}

public record ModFolder(string Path, string RomPath);
public record ModFile(string Path, string RomPath);
public record Arm9PatchData(uint Address, string Data);
public record Arm9PatchFile(uint Address, string Path);