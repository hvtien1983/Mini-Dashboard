using System.Text.Json;

namespace MiniDashboard.Widgets.GitHubWatch;

public static class GitHubJson
{
    private static JsonElement At(this JsonElement node, params ReadOnlySpan<string> path)
    {
        foreach (string key in path)
            if (node.ValueKind != JsonValueKind.Object || !node.TryGetProperty(key, out node)) return default;
        return node;
    }

    private static IEnumerable<JsonElement> Items(this JsonElement node)
        => node.ValueKind == JsonValueKind.Array ? node.EnumerateArray() : [];

    private static string? Text(this JsonElement node, string key)
        => node.At(key) is { ValueKind: JsonValueKind.String } field ? field.GetString() : null;

    private static DateTimeOffset? Date(this JsonElement node, string key)
        => node.At(key) is { ValueKind: JsonValueKind.String } date && date.TryGetDateTimeOffset(out var time) ? time : null;

    private static int Number(this JsonElement node, string key)
        => node.At(key) is { ValueKind: JsonValueKind.Number } n && n.TryGetInt32(out int value) ? value : -1;

    public static bool IsLimited(JsonElement root) => root.At("errors").Items().Any(e =>
        e.Text("type") == "RATE_LIMITED" || e.At("extensions").Text("code") == "RATE_LIMITED");

    internal static bool IsLimitMessage(JsonElement root) =>
        root.Text("message")?.Contains("rate limit", StringComparison.OrdinalIgnoreCase) == true;

    public static (string[] Names, string? Next) ReadCatalog(JsonElement root)
    {
        var repos = root.At("data", "viewer", "repositories");
        var info = repos.At("pageInfo");
        // Tổ chức bật SAML hay chặn ứng dụng trả errors kèm node null: vẫn dùng phần đọc được.
        if (repos.At("nodes").ValueKind != JsonValueKind.Array ||
            info.At("hasNextPage").ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw new JsonException();
        var names = repos.At("nodes").Items().Where(r => r.At("isArchived").ValueKind != JsonValueKind.True)
            .Select(r => r.Text("nameWithOwner")).Where(GitHubLinks.IsRepository).Cast<string>().ToArray();
        if (!info.At("hasNextPage").GetBoolean()) return (names, null);
        return (names, info.Text("endCursor") ?? throw new JsonException());
    }

    public static IReadOnlyList<Repository> ReadBatch(JsonElement root, IReadOnlyList<string> keys)
    {
        var errors = new HashSet<string>();
        foreach (var error in root.At("errors").Items())
        {
            var alias = error.At("path").Items().FirstOrDefault();
            if (alias.ValueKind != JsonValueKind.String || alias.GetString() is not { } key)
                throw new JsonException();
            errors.Add(key);
        }
        if (root.At("data").ValueKind != JsonValueKind.Object && errors.Count == 0) throw new JsonException();
        var rows = new List<Repository>();
        for (int i = 0; i < keys.Count; i++)
        {
            string alias = $"r{i}";
            var repo = root.At("data", alias);
            rows.Add(errors.Contains(alias) ? Repository.Unavailable(keys[i]) : ReadRepo(keys[i], repo));
        }
        return rows;
    }

    private static Repository ReadRepo(string key, JsonElement repo)
    {
        var connection = repo.At("pullRequests");
        int total = connection.Number("totalCount");
        if (total < 0 || connection.At("nodes").ValueKind != JsonValueKind.Array) return Repository.Unavailable(key);
        string name = repo.Text("nameWithOwner") ?? key;
        var url = GitHubLinks.Safe(repo.Text("url"), $"https://github.com/{key}").TrimEnd('/');
        var pulls = new List<PullRequest>();
        foreach (var node in connection.At("nodes").Items())
        {
            int number = node.Number("number");
            if (number < 1) return Repository.Unavailable(key);
            var link = GitHubLinks.Safe(node.Text("url"), $"{url}/pull/{number}");
            var commit = node.At("commits", "nodes").Items().LastOrDefault().At("commit");
            var oid = node.Text("headRefOid") ?? commit.Text("oid") ?? "";
            pulls.Add(new(number, node.Text("title") ?? "", link,
                node.At("isDraft").ValueKind != JsonValueKind.False, node.Date("createdAt"), node.Date("updatedAt"),
                node.Text("mergeable") ?? "UNKNOWN", node.Text("reviewDecision"), oid,
                ReadBuild(commit, link, link, oid)));
        }
        var history = repo.At("defaultBranchRef", "target", "history", "nodes").Items();
        var branch = history.Take(10).Select(c => ReadBuild(c, $"{url}/actions",
            $"{url}/commit/{c.Text("oid")}", "")).FirstOrDefault(b => b != null);
        return new(key, name, url, repo.Text("viewerPermission") ?? "", total, pulls, branch,
            NewestNumber: repo.At("newest", "nodes").Items().FirstOrDefault().Number("number"));
    }

    private static BuildInfo? ReadBuild(JsonElement commit, string fallback, string externalFallback, string head)
    {
        var rollup = commit.At("statusCheckRollup");
        if (rollup.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;
        var state = rollup.Text("state") ?? "PENDING";
        var checks = rollup.At("contexts", "nodes").Items();
        var check = state is "FAILURE" or "ERROR"
            ? checks.FirstOrDefault(c => c.Text("conclusion") is "FAILURE" or "TIMED_OUT" or "CANCELLED"
                or "ACTION_REQUIRED" or "STARTUP_FAILURE" || c.Text("state") is "FAILURE" or "ERROR")
            : checks.FirstOrDefault(c => c.Text("detailsUrl") != null || c.Text("targetUrl") != null);
        string? target = check.Text("detailsUrl") ?? check.Text("targetUrl");
        return new(commit.Text("oid") ?? head, commit.Date("committedDate"), state,
            string.IsNullOrWhiteSpace(target) ? fallback : GitHubLinks.Safe(target, externalFallback));
    }
}
