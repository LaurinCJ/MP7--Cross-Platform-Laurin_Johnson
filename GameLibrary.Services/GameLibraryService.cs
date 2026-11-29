using GameLibrary.Services.Models;
using GameLibrary.Services.Storage;

namespace GameLibrary.Services;

//The console client calls this layer rather than reading or writing JSON itself.
public sealed class GameLibraryService
{
    private readonly JsonGameRepository repository;
    private List<Game> games;

    public string DataFilePath => repository.FilePath;

    public GameLibraryService(JsonGameRepository repository)
    {
        this.repository = repository;
        games = repository.Load();

        //Reject damaged records before allowing any operation that could overwrite the file.
        if (games.Any(game => game is null || game.Id <= 0
            || string.IsNullOrWhiteSpace(game.Title) || game.Title.Length > 100
            || string.IsNullOrWhiteSpace(game.Platform) || game.Platform.Length > 100
            || !Enum.IsDefined(game.Status))
            || games.Select(game => game.Id).Distinct().Count() != games.Count)
        {
            throw new InvalidDataException("The saved library contains invalid or duplicate game records.");
        }
    }

    public IReadOnlyList<Game> GetAll()
    {
        return games.OrderBy(game => game.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(game => game.Id).ToList();
    }

    public IReadOnlyList<Game> Search(string searchText)
    {
        string term = ValidateText(searchText, "Search text");
        return GetAll().Where(game =>
            game.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
            || game.Platform.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    public Game Add(string title, string platform, PlayStatus status)
    {
        title = ValidateText(title, "Title");
        platform = ValidateText(platform, "Platform");
        ValidateStatus(status);

        if (games.Any(game => game.Title.Equals(title, StringComparison.OrdinalIgnoreCase)
            && game.Platform.Equals(platform, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("That game is already in the library for that platform.");
        }

        int maximumId = games.Count == 0 ? 0 : games.Max(game => game.Id);
        if (maximumId == int.MaxValue)
        {
            throw new InvalidOperationException("No more game IDs are available.");
        }

        Game newGame = new()
        {
            Id = maximumId + 1,
            Title = title,
            Platform = platform,
            Status = status
        };

        List<Game> updatedGames = [.. games, newGame];
        Commit(updatedGames);
        return newGame;
    }

    public void UpdateStatus(int id, PlayStatus status)
    {
        ValidateStatus(status);
        Game existing = Find(id);
        List<Game> updatedGames = games.Select(game => game.Id == id
            ? existing with { Status = status } : game).ToList();
        Commit(updatedGames);
    }

    public void Remove(int id)
    {
        Find(id);
        Commit(games.Where(game => game.Id != id).ToList());
    }

    public Game Find(int id)
    {
        return games.FirstOrDefault(game => game.Id == id)
            ?? throw new ArgumentException("No game has that ID.");
    }

    private void Commit(List<Game> updatedGames)
    {
        //Only change the in-memory library after its file was saved successfully.
        repository.Save(updatedGames);
        games = updatedGames;
    }

    private static string ValidateText(string value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{field} cannot be blank.");
        }

        string cleaned = value.Trim();
        if (cleaned.Length > 100 || cleaned.Any(char.IsControl))
        {
            throw new ArgumentException($"{field} must be 100 characters or fewer without control characters.");
        }

        return cleaned;
    }

    private static void ValidateStatus(PlayStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentException("Choose one of the listed play statuses.");
        }
    }
}
