using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using DynamicData.Tests;
using HaroohieClub.NitroPacker.Nitro.Card;
using HaroohieClub.NitroPacker.Nitro.Fs;

namespace ITDSWrapper.Mods;

public static class ModHandler
{
    public const int ModFileFormat = 1;
    public const int ModNameMaxLength = 32;
    public const int ModAuthorMaxLength = 32;
    public const int ModVersionMaxLength = 10;
    public const int ModGameVersionMaxLength = 32;

    public static Dictionary<string, ITDSModManifest> GetAvailableMods()
    {
        string? modsDir = GetModsDir();
        if (string.IsNullOrEmpty(modsDir))
            return [];

        string[] modPaths = [.. Directory.GetFiles(modsDir, "*.itdspatch").Where(m => !string.IsNullOrEmpty(m))];
        Dictionary<string, ITDSModManifest> mods = new();
        foreach (string modPath in modPaths)
        {
            try
            {
                using FileStream zipStream = File.OpenRead(modPath);
                using ZipArchive zip = new(zipStream);
                using Stream? manifestStream = zip.GetEntry("manifest.json")?.Open();
                if (manifestStream is null)
                {
                    continue;
                }

                ITDSModManifest? manifest = JsonSerializer.Deserialize<ITDSModManifest>(manifestStream);
                if (manifest is null)
                {
                    continue;
                }
                if (!string.IsNullOrWhiteSpace(manifest.Tag) &&
                    !Enum.TryParse(manifest.Tag, true, out ModTag _))
                {
                    continue;
                }

                mods.Add(Path.GetFileNameWithoutExtension(modPath), manifest);
            }
            catch
            {
                // ignored
            }
        }

        return mods;
    }

    public static byte[] ApplyMods(Stream romStream, List<string> modNames)
    {
        if (modNames.Count == 0)
            return GetRomBytes(romStream);

        string? modsDir = GetModsDir();
        if (string.IsNullOrEmpty(modsDir))
            return GetRomBytes(romStream);

        List<(ITDSModManifest, ZipArchive)> mods = [];
        List<string> modLoadingErrors = [];
        // We store these to close later
        foreach (string modName in modNames)
        {
            try
            {
                string modPath = Path.Combine(modsDir, $"{modName}.itdspatch");
                if (!File.Exists(modPath))
                {
                    modLoadingErrors.Add($"Failed to load mod {modName}: mod not found on disk!");
                    continue;
                }

                FileStream zipStream = File.OpenRead(modPath);
                ZipArchive zip = new(zipStream);
                using Stream? manifestStream = zip.GetEntry("manifest.json")?.Open();
                if (manifestStream is null)
                {
                    modLoadingErrors.Add($"Failed to load mod {modName}: mod manifest not found!");
                    continue;
                }

                ITDSModManifest? manifest = JsonSerializer.Deserialize<ITDSModManifest>(manifestStream);
                if (manifest is null)
                {
                    modLoadingErrors.Add($"Failed to load mod {modName}: mod manifest could not be deserialized!");
                    continue;
                }

                if (manifest.FileFormat != ModFileFormat)
                {
                    modLoadingErrors.Add($"Failed to load mod {modName}: mod file format {manifest.FileFormat} " +
                                         $"did not match accepted format {ModFileFormat}");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(manifest.Name))
                {
                    manifest.Name = modName;
                }

                // Truncate to limits
                manifest.Name = manifest.Name.Length > ModNameMaxLength ? manifest.Name[..ModNameMaxLength] : manifest.Name;
                manifest.Author = manifest.Author.Length > ModAuthorMaxLength ? manifest.Author[..ModAuthorMaxLength] : manifest.Author;
                manifest.Version = manifest.Version.Length > ModVersionMaxLength ? manifest.Version[..ModVersionMaxLength] : manifest.Version;
                manifest.GameVersion = manifest.GameVersion.Length > ModGameVersionMaxLength ? manifest.GameVersion[..ModGameVersionMaxLength] : manifest.GameVersion;

                mods.Add((manifest, zip));
            }
            catch (Exception ex)
            {
                modLoadingErrors.Add($"Failed to load mod {modName}: {ex}");
            }
        }

        if (mods.Count == 0)
        {
            foreach ((_, ZipArchive zip) in mods)
            {
                zip.Dispose();
            }
            if (modLoadingErrors.Count > 0)
            {
                File.WriteAllLines(Path.Combine(modsDir, "load_failures.log"), modLoadingErrors);
            }
            return GetRomBytes(romStream);
        }

        // We split this try out from the above -- if any mod fails to apply, we don't want to apply any of them
        // because of unexpected effects. Additionally, we get the rom bytes here so that we can return them
        // without the stream closing after creating the Rom.
        byte[] romBytes = GetRomBytes(romStream);
        romStream.Seek(0, SeekOrigin.Begin);
        string currentMod = string.Empty;
        try
        {
            Rom rom = new(romStream);

            foreach ((ITDSModManifest manifest, ZipArchive zip) in mods)
            {
                currentMod = manifest.Name;

                foreach (ModFolder folder in manifest.Folders)
                {
                    string folderPath = folder.Path.EndsWith('/') ? folder.Path : $"{folder.Path}/";
                    string romPath = folder.RomPath.StartsWith('/') ? folder.RomPath : $"/{folder.RomPath}";

                    foreach (ZipArchiveEntry entry in zip.Entries)
                    {
                        if (entry.FullName.StartsWith(folderPath) && entry.Length > 0)
                        {
                            using Stream entryStream = entry.Open();
                            byte[] entryData = new byte[entry.Length];
                            entryStream.ReadExactly(entryData);
                            SetRomFileData(rom, Path.Combine(romPath, entry.FullName[folderPath.Length..]), entryData);
                        }
                    }
                }

                foreach (ModFile file in manifest.Files)
                {
                    string romPath = file.RomPath.StartsWith('/') ? file.RomPath : $"/{file.RomPath}";
                    ZipArchiveEntry? entry = zip.GetEntry(file.Path);
                    using Stream? entryStream = entry?.Open();
                    if (entryStream is null)
                        continue;
                    byte[] entryData = new byte[entry!.Length];
                    entryStream.ReadExactly(entryData);
                    SetRomFileData(rom, romPath, entryData);
                }

                foreach (Arm9PatchData patch in manifest.Arm9Patches)
                {
                    if (patch.Data.Length % 2 != 0)
                        continue;

                    List<byte> data = [];
                    for (int i = 0; i < patch.Data.Length; i += 2)
                    {
                        data.Add(byte.Parse(patch.Data[i..(i + 2)], NumberStyles.HexNumber));
                    }

                    for (int i = 0; i < data.Count; i++)
                    {
                        rom.Arm9Binary[patch.Address - rom.Header.Arm9RamAddress + i] = data[i];
                    }
                }

                foreach (Arm9PatchFile patch in manifest.Arm9PatchFiles)
                {
                    ZipArchiveEntry? entry = zip.GetEntry(patch.Path);
                    using Stream? entryStream = entry?.Open();
                    if (entryStream is null)
                        continue;
                    byte[] data = new byte[entry!.Length];
                    entryStream.ReadExactly(data);

                    for (int i = 0; i < data.Length; i++)
                    {
                        rom.Arm9Binary[patch.Address - rom.Header.Arm9RamAddress + i] = data[i];
                    }
                }
            }

            foreach ((_, ZipArchive zip) in mods)
            {
                zip.Dispose();
            }
            if (modLoadingErrors.Count > 0)
            {
                File.WriteAllLines(Path.Combine(modsDir, "load_failures.log"), modLoadingErrors);
            }
            return rom.Write();
        }
        catch (Exception ex)
        {
            modLoadingErrors.Add($"Failed to load mod {currentMod}: {ex}");
        }

        foreach ((_, ZipArchive zip) in mods)
        {
            zip.Dispose();
        }
        if (modLoadingErrors.Count > 0)
        {
            File.WriteAllLines(Path.Combine(modsDir, "load_failures.log"), modLoadingErrors);
        }

        return romBytes;
    }

    public static bool IsModCompatible(ITDSModManifest manifest)
    {
        // todo replace this with something that checks the version string (We dont have this yet lol)
        // temporary
        return true;
    }

    public static string? GetModsDir()
    {
        string? modsDir;
        if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
        {
            modsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mods");
        }
        else if (OperatingSystem.IsMacOS())
        {
            modsDir = Path.Combine(
                Directory.GetParent(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory)!.FullName)!.FullName,
                "mods");
        }
        else
        {
            return null;
        }

        if (!string.IsNullOrEmpty(modsDir) && !Directory.Exists(modsDir))
        {
            Directory.CreateDirectory(modsDir);
        }

        return modsDir;
    }

    private static byte[] GetRomBytes(Stream romStream)
    {
        byte[] romBytes = new byte[romStream.Length];
        romStream.ReadExactly(romBytes);
        return romBytes;
    }

    private static void SetRomFileData(Rom rom, string path, byte[] data)
    {
        int dirId = 0;
        string dirName = Path.GetDirectoryName(path.StartsWith('/') ? path[1..] : path)!;
        string[] parts = dirName.Split('/');

        if (parts.Length == 0 || parts[0].Length == 0)
        {
            dirId = 0;
        }
        else
        {
            int partIdx = 0;
            bool done = false;
            while (partIdx < parts.Length && !done)
            {
                foreach (NameTableEntry entry in rom.FileNameTable.NameTable[dirId])
                {
                    if (entry.Type == NameTableEntryType.Directory)
                    {
                        if (entry.Name != parts[partIdx])
                            continue;

                        dirId = entry.DirectoryId & 0xFFF;

                        if (++partIdx == parts.Length)
                            done = true;

                        break;
                    }
                }
            }
        }

        int fileId = rom.FileNameTable.DirectoryTable[dirId].EntryFileId;
        for (int i = 0; i < rom.FileNameTable.NameTable[dirId].Length; i++)
        {
            NameTableEntry entry = rom.FileNameTable.NameTable[dirId][i];

            if (entry.Type == NameTableEntryType.EndOfDirectory)
                break;

            if (entry.Type == NameTableEntryType.File)
            {
                if (entry.Name == Path.GetFileName(path))
                {
                    rom.FileData[fileId].Data = data;
                }

                fileId++;
            }
        }
    }
}
