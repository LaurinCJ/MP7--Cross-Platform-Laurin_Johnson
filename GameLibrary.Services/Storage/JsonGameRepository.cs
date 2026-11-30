using System.Text.Json;
using System.Text.Json.Serialization;
using GameLibrary.Services.Models;

namespace GameLibrary.Services.Storage;

//This class handles files only. Menu input and library operations belong in other classes.
public sealed class JsonGameRepository
{
    private readonly JsonSerializerOptions options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public string FilePath { get; }

    public JsonGameRepository(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
    }

    public List<Game> Load()
    {
        try
        {
            using FileStream stream = File.OpenRead(FilePath);
            return JsonSerializer.Deserialize<List<Game>>(stream, options)
                ?? throw new InvalidDataException("The saved game library contains null instead of a list.");
        }
        catch (FileNotFoundException)
        {
            return [];
        }
        catch (DirectoryNotFoundException)
        {
            //A first run starts with an empty library and creates its folder when saving.
            return [];
        }
        catch (JsonException ex)
        {
            //Do not silently replace an unreadable library with an empty one.
            throw new InvalidDataException("The saved game library contains invalid JSON.", ex);
        }
    }

    public void Save(IReadOnlyList<Game> games)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        string temporaryPath = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";

        try
        {
            //Write beside the original before replacing it, so a failed write preserves existing data.
            using (FileStream stream = File.Create(temporaryPath))
            {
                JsonSerializer.Serialize(stream, games, options);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, FilePath, overwrite: true);
        }
        finally
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (IOException)
            {
                //A leftover temporary file must not hide the original save error.
            }
            catch (UnauthorizedAccessException)
            {
                //Cleanup is best effort; the original library remains the authoritative file.
            }
        }
    }
}
