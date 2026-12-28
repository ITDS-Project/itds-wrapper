using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DiscUtils.Fat;
using DiscUtils.Streams;
using Libretro.NET;

namespace ITDSWrapper.Core;

public class SaveFileManager
{
    private const string SaveFileName = "itds-demo.sav";
    
    public static byte[]? GetSaveFile()
    {
        string saveDir = Path.GetFullPath(RetroWrapper.GetDirectoryForPlatform("saves"));
        
        string sdCardPath = Path.Combine(saveDir, "melonDS DS", "dldi_sd_card.bin");
        if (OperatingSystem.IsWindows())
        {
            string sdCardCopyPath = Path.Combine(saveDir, "melonDS DS", "dldi_sd_card_copy.bin");
            Thread.Sleep(500); // Sleep for just a sec before copying the SD card to get write updates
            File.Copy(sdCardPath, sdCardCopyPath, true);
            sdCardPath = sdCardCopyPath;
        }

        byte[] sdCardBytes = File.ReadAllBytes(sdCardPath);
        using MemoryStream sdCardStream = new(sdCardBytes[0x7E00..]);
        using FatFileSystem sdCardFat = new(sdCardStream, Ownership.None);
        if (!sdCardFat.FileExists(SaveFileName))
        {
            return null;
        }

        using SparseStream savStream = sdCardFat.OpenFile(SaveFileName, FileMode.Open);
        byte[] savFile = new byte[savStream.Length];
        savStream.ReadExactly(savFile);
        
        if (OperatingSystem.IsWindows())
        {
            File.Delete(sdCardPath);
        }

        return savFile;
    }

    public static async Task SetSaveFile(byte[] saveFile)
    {
        string saveDir = Path.GetFullPath(RetroWrapper.GetDirectoryForPlatform("saves"));
        string sdCardPath = Path.Combine(saveDir, "melonDS DS", "dldi_sd_card.bin");
        
        if (!File.Exists(sdCardPath))
        {
            return;
        }
        
        byte[] sdCardBytes = await File.ReadAllBytesAsync(sdCardPath);
        await using SparseMemoryStream sdCardStream = new();
        sdCardStream.Write(sdCardBytes[0x7E00..]);
        sdCardStream.Seek(0, SeekOrigin.Begin);

        using FatFileSystem sdCardFat = new(sdCardStream, Ownership.None);
        if (sdCardFat.FileExists(SaveFileName))
        {
            await using SparseStream savStream =
                sdCardFat.OpenFile(SaveFileName, FileMode.Open, FileAccess.Write);
            await savStream.WriteAsync(saveFile, 0, saveFile.Length);
            await savStream.FlushAsync();
        }
        else
        {
            await using SparseStream savStream =
                sdCardFat.OpenFile(SaveFileName, FileMode.CreateNew, FileAccess.Write);
            await savStream.WriteAsync(saveFile, 0, saveFile.Length);
            await savStream.FlushAsync();
            byte[] oldSdCardBytes = sdCardBytes;
            sdCardBytes = new byte[0x7E00 + sdCardStream.Length];
            Array.Copy(oldSdCardBytes, sdCardBytes, oldSdCardBytes.Length);
        }

        byte[] sdCardStreamBytes = new byte[sdCardStream.Length];
        sdCardStream.Seek(0, SeekOrigin.Begin);
        sdCardStream.ReadExactly(sdCardStreamBytes);
        Array.Copy(sdCardStreamBytes, 0, sdCardBytes, 0x7E00, sdCardStream.Length);
        await File.WriteAllBytesAsync(sdCardPath, sdCardBytes);
    }
}