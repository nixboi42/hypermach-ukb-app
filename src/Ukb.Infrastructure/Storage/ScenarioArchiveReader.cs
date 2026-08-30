using SharpCompress.Archives;
using SharpCompress.Common;
using SharpCompress.Readers;

namespace Ukb.Infrastructure.Storage;

public interface IScenarioArchiveReader
{
    string ExtractWorkbook(string archivePath,string destinationDirectory,string password);
}

public sealed class ScenarioArchiveReader:IScenarioArchiveReader
{
    public string ExtractWorkbook(string archivePath,string destinationDirectory,string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationDirectory);
        if (!File.Exists(archivePath)) throw new FileNotFoundException("Scenario archive was not found.", archivePath);
        Directory.CreateDirectory(destinationDirectory);
        using IArchive archive=ArchiveFactory.OpenArchive(archivePath,ReaderOptions.ForFilePath.WithPassword(password));
        IArchiveEntry? entry=archive.Entries.FirstOrDefault(static x=>!x.IsDirectory&&x.Key is { Length: > 0 } key&&key.EndsWith(".xlsx",StringComparison.OrdinalIgnoreCase));
        if(entry is null)throw new InvalidDataException("Archive contains no XLSX workbook.");
        string? key=entry.Key;
        if(string.IsNullOrWhiteSpace(key))throw new InvalidDataException("The XLSX archive entry has no valid name.");
        string safeName=Path.GetFileName(key.Replace('\\','/'));
        if(string.IsNullOrWhiteSpace(safeName)||safeName is "." or "..")throw new InvalidDataException("The XLSX archive entry has an unsafe name.");
        string destination=Path.GetFullPath(Path.Combine(destinationDirectory,safeName));
        string destinationRoot=Path.GetFullPath(destinationDirectory)+Path.DirectorySeparatorChar;
        if(!destination.StartsWith(destinationRoot,StringComparison.Ordinal))throw new InvalidDataException("The XLSX archive entry would escape the destination directory.");
        using FileStream output=new(destination,FileMode.Create,FileAccess.Write,FileShare.None);
        entry.WriteTo(output);return destination;
    }
}
