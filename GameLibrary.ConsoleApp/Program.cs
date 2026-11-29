using System.Runtime.InteropServices;
using GameLibrary.ConsoleApp;
using GameLibrary.Services;
using GameLibrary.Services.Storage;

Console.WriteLine("GAME LIBRARY - Minor Project 7");
Console.WriteLine($"Operating system: {RuntimeInformation.OSDescription}");
Console.WriteLine($"Runtime: {RuntimeInformation.FrameworkDescription}");

//Resolve the user's data folder through .NET instead of assuming a Windows or Linux path.
string dataDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
if (string.IsNullOrWhiteSpace(dataDirectory))
{
    dataDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
}

if (string.IsNullOrWhiteSpace(dataDirectory))
{
    Console.Error.WriteLine("Could not locate a user folder for saving the library.");
    return 1;
}

string dataPath = Path.Combine(dataDirectory, "MinorProject7", "games.json");

try
{
    JsonGameRepository repository = new(dataPath);
    GameLibraryService service = new(repository);
    new ConsoleMenu(service).Run();
    return 0;
}
catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
    or System.Security.SecurityException)
{
    Console.Error.WriteLine($"The library could not be opened: {ex.Message}");
    Console.Error.WriteLine($"Data file: {dataPath}");
    Console.Error.WriteLine("The app has stopped to protect any existing saved data.");
    return 1;
}
