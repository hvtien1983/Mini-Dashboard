namespace MiniDashboard.Widgets.GitHubWatch;

public sealed record WatchState
{
    public int Version { get; init; } = 1;
    public string? Username { get; init; }
    public string[] Repositories { get; init; } = [];
    public Dictionary<string, RepoMark> Marks { get; init; } = [];
}

public sealed record RepoMark
{
    public int HighestNumber { get; init; }
    public HashSet<string> BranchFailures { get; init; } = [];
    public Dictionary<int, HashSet<string>> PrFailures { get; init; } = [];
}

public sealed record BuildInfo(string Oid, DateTimeOffset? CommittedAt, string State, string Url)
{
    public bool Failed => State is "FAILURE" or "ERROR";
}

public sealed record PullRequest(int Number, string Title, string Url, bool IsDraft, DateTimeOffset? CreatedAt,
    DateTimeOffset? UpdatedAt, string Mergeable, string? ReviewDecision, string HeadRefOid, BuildInfo? Build);

public sealed record Repository(string Key, string Name, string Url, string Permission, int TotalCount,
    IReadOnlyList<PullRequest> Pulls, BuildInfo? Build, string? Error = null, int NewestNumber = 0)
{
    public static Repository Unavailable(string key) =>
        new(key, key, $"https://github.com/{key}", "", 0, [], null, "Không đọc được dự án");
}

public sealed record Catalog(IReadOnlyList<string> Names, bool Truncated);
public sealed record WatchNotice(bool IsFailure, string Message, string Url);
public sealed record WatchUpdate(WatchState State, IReadOnlyList<WatchNotice> Notices);

public static class GitHubLinks
{
    public static bool IsGitHub(string? value) => Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri is { Scheme: "https", Host: "github.com", IsDefaultPort: true, UserInfo.Length: 0 };

    public static string Safe(string? value, string fallback) => IsGitHub(value) ? value! : fallback;

    public static bool IsRepository(string? name) => name?.Split('/') is [var owner, var repo]
        && ValidPart(owner) && ValidPart(repo);

    private static bool ValidPart(string part) => part.Length is > 0 and <= 100 && part is not ("." or "..")
        && part.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
}
