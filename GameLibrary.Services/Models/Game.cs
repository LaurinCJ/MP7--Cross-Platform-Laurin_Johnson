namespace GameLibrary.Services.Models;

//Records with init-only properties keep callers from changing saved games behind the service.
public sealed record Game
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Platform { get; init; } = string.Empty;
    public PlayStatus Status { get; init; } = PlayStatus.Backlog;
}
