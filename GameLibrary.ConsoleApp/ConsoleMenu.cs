using GameLibrary.Services;
using GameLibrary.Services.Models;

namespace GameLibrary.ConsoleApp;

//All console interaction stays in the client; the service has no dependency on Console.
internal sealed class ConsoleMenu
{
    private readonly GameLibraryService service;

    public ConsoleMenu(GameLibraryService service)
    {
        this.service = service;
    }

    public void Run()
    {
        Console.WriteLine($"Data file: {service.DataFilePath}");
        Console.WriteLine("Changes are saved automatically after each successful operation.");

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("1. View all games");
            Console.WriteLine("2. Add a game");
            Console.WriteLine("3. Search by title or platform");
            Console.WriteLine("4. Change a game's play status");
            Console.WriteLine("5. Remove a game");
            Console.WriteLine("0. Exit");
            Console.Write("Choose an option: ");

            //A closed input stream also exits cleanly when running through a remote terminal.
            string? choice = Console.ReadLine()?.Trim();
            if (choice is null or "0")
            {
                Console.WriteLine("Goodbye!");
                return;
            }

            try
            {
                switch (choice)
                {
                    case "1":
                        DisplayGames(service.GetAll());
                        break;
                    case "2":
                        AddGame();
                        break;
                    case "3":
                        DisplayGames(service.Search(ReadText("Title or platform to find: ")));
                        break;
                    case "4":
                        ChangeStatus();
                        break;
                    case "5":
                        RemoveGame();
                        break;
                    default:
                        Console.WriteLine("Please choose one of the menu numbers.");
                        break;
                }
            }
            catch (EndOfStreamException)
            {
                Console.WriteLine("\nInput closed. Goodbye!");
                return;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                Console.WriteLine($"Could not complete that action: {ex.Message}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                or System.Security.SecurityException)
            {
                Console.WriteLine($"Could not save the change: {ex.Message}");
                Console.WriteLine("The change was not applied. Check access to the data folder.");
            }
        }
    }

    private void AddGame()
    {
        string title = ReadText("Game title: ");
        string platform = ReadText("Platform: ");
        PlayStatus status = ReadStatus();
        Game added = service.Add(title, platform, status);
        Console.WriteLine($"Added and saved \"{added.Title}\" with ID {added.Id}.");
    }

    private void ChangeStatus()
    {
        if (!ShowGamesForSelection())
        {
            return;
        }

        int id = ReadId();
        Game game = service.Find(id);
        Console.WriteLine($"Selected: {game.Title} ({game.Platform})");
        service.UpdateStatus(id, ReadStatus());
        Console.WriteLine("Play status updated and saved.");
    }

    private void RemoveGame()
    {
        if (!ShowGamesForSelection())
        {
            return;
        }

        int id = ReadId();
        Game game = service.Find(id);
        string answer = ReadText($"Remove \"{game.Title}\" ({game.Platform})? Type y to confirm: ");
        if (!answer.Equals("y", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Removal canceled.");
            return;
        }

        service.Remove(id);
        Console.WriteLine("Game removed and library saved.");
    }

    private bool ShowGamesForSelection()
    {
        IReadOnlyList<Game> games = service.GetAll();
        DisplayGames(games);
        return games.Count > 0;
    }

    private static void DisplayGames(IReadOnlyList<Game> games)
    {
        Console.WriteLine();
        if (games.Count == 0)
        {
            Console.WriteLine("No games found.");
            return;
        }

        //Separate labeled lines remain readable in narrow SSH windows and preserve long titles.
        foreach (Game game in games)
        {
            Console.WriteLine($"[{game.Id}] {game.Title}");
            Console.WriteLine($"    Platform: {game.Platform} | Status: {StatusLabel(game.Status)}");
        }

        Console.WriteLine($"Games shown: {games.Count}");
    }

    private static PlayStatus ReadStatus()
    {
        Console.WriteLine("1. Backlog  2. Playing  3. Completed  4. On hold");
        while (true)
        {
            string input = ReadText("Play status: ");
            if (int.TryParse(input, out int number) && Enum.IsDefined((PlayStatus)number))
            {
                return (PlayStatus)number;
            }

            Console.WriteLine("Enter a number from 1 to 4.");
        }
    }

    private static int ReadId()
    {
        while (true)
        {
            if (int.TryParse(ReadText("Game ID: "), out int id) && id > 0)
            {
                return id;
            }

            Console.WriteLine("Enter a positive whole-number ID from the list.");
        }
    }

    private static string ReadText(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine()?.Trim() ?? throw new EndOfStreamException();
    }

    private static string StatusLabel(PlayStatus status)
    {
        return status == PlayStatus.OnHold ? "On hold" : status.ToString();
    }
}
