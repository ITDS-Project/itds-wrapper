using System;
using System.IO;
using System.IO.Compression;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using ITDSWrapper.Assets;
using ITDSWrapper.ViewModels;
using ReactiveUI;

namespace ITDSWrapper.Mods;

public class ModListEntry : ViewModelBase
{
    
    private static readonly Uri DefaultIconUri =
        new("avares://ITDSWrapper/Assets/ModList/DefaultModIcon.png");

    private static readonly PixelSize RequiredIconSize = new(150, 150);
    
    public required ITDSModManifest ModManifest
    {
        get;
        set
        {
            field = value;
            this.RaisePropertyChanged(nameof(NameString));
            this.RaisePropertyChanged(nameof(AuthorString));
            this.RaisePropertyChanged(nameof(VersionString));
            this.RaisePropertyChanged(nameof(ModifiesCode));
            this.RaisePropertyChanged(nameof(ModifiesAssets));
            this.RaisePropertyChanged(nameof(TagTypeString));
            this.RaisePropertyChanged(nameof(TagString));
            this.RaisePropertyChanged(nameof(TagTypeString));
            this.RaisePropertyChanged(nameof(IsCompatible));
            this.RaisePropertyChanged(nameof(CompatibilityString));
            this.RaisePropertyChanged(nameof(CompatibilitySupportString));
            this.RaisePropertyChanged(nameof(CompatibilityIconPath));
            this.RaisePropertyChanged(nameof(CompatibilityIcon));
        }
    }
    
    public required bool Enabled { get; set; }
    public required string ModFile { get; init; }
    
    public Bitmap Icon => LoadIcon();

    public string NameString => string.IsNullOrWhiteSpace(ModManifest.Name) ? ModFile : ModManifest.Name;
    public string AuthorString => string.IsNullOrWhiteSpace(ModManifest.Author) ? Strings.ModListUnknownAuthor : $"{Strings.ModListModAuthor}{ModManifest.Author}";
    public string VersionString => $"v{(ModManifest.Version.StartsWith("v") ? ModManifest.Version[1..] : ModManifest.Version)}";

    public bool ModifiesCode => ModManifest.Arm9Patches.Count > 0 || ModManifest.Arm9PatchFiles.Count > 0;
    public bool ModifiesAssets => ModManifest.Files.Count > 0 || ModManifest.Folders.Count > 0;

    public string TagString => ModManifest.GetTag() switch
    {
        ModTag.QualityOfLife => Strings.ModListModTagQualityOfLife,
        ModTag.TexturePack => Strings.ModListModTagTexturePack,
        ModTag.ModelsPack => Strings.ModListModTagModelsPack,
        ModTag.AudioPack => Strings.ModListModTagAudioPack,
        ModTag.Combat => Strings.ModListModTagCombat,
        ModTag.Locations => Strings.ModListModTagLocations,
        ModTag.NPCs => Strings.ModListModTagNPCs,
        ModTag.Quests => Strings.ModListModTagQuests,
        ModTag.NewStory => Strings.ModListModTagNewStory,
        ModTag.EquipmentAndItems => Strings.ModListModTagEquipmentAndItems,
        ModTag.Localisation => Strings.ModListModTagLocalisation,
        ModTag.Gameplay => Strings.ModListModTagGameplay,
        _ => Strings.ModListModTagMisc
    };
    public string TagTypeString => ModifiesCode && ModifiesAssets ? Strings.ModListModTypeCodeAndAssets : (ModifiesCode ? Strings.ModListModTypeCodeOnly : Strings.ModListModTypeAssetsOnly);

    public bool IsCompatible => ModHandler.IsModCompatible(ModManifest); // todo return value based on a static method in ModHandler ig 
    public string CompatibilityString => IsCompatible
        ? Strings.ModListModCompatibilityStateCompatible
        : Strings.ModListModCompatibilityStateIncompatible;
    public string CompatibilitySupportString => $"{Strings.ModListModCompatibilitySupports}v{ModManifest.GameVersion}";
    public string CompatibilityIconPath => IsCompatible
        ? "avares://ITDSWrapper/Assets/ModList/ModCompatible.png"
        : "avares://ITDSWrapper/Assets/ModList/ModIncompatible.png";
    public Bitmap CompatibilityIcon =>
        new(AssetLoader.Open(new Uri(CompatibilityIconPath)));

    private Bitmap LoadIcon()
    {
        string modFile = Path.Join(ModHandler.GetModsDir(), $"{ModFile}.itdspatch");
        if (Path.Exists(modFile))
        {
            using FileStream zipStream = File.OpenRead(modFile);
            using ZipArchive zip = new(zipStream);
            ZipArchiveEntry? entry = zip.GetEntry("icon.png");
            if (entry is not null)
            {
                try
                {
                    using Stream iconStream = entry.Open();
                    using MemoryStream buffer = new();
                    iconStream.CopyTo(buffer);
                    buffer.Position = 0;

                    Bitmap bitmap = new(buffer);
                    if (bitmap.PixelSize == RequiredIconSize)
                    {
                        return bitmap;
                    }

                    bitmap.Dispose();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                {
                    // ignored - invalid mod icon :(
                }
            }   
        }

        using var defaultStream = AssetLoader.Open(DefaultIconUri);
        return new Bitmap(defaultStream);
    }
    
}