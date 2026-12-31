using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace MiniDashboard.Widgets.GitHubWatch;

public sealed class GitHubExpiredException() : Exception("Đăng nhập GitHub đã hết hạn");
public sealed class GitHubLimitException(DateTimeOffset retryAt) : Exception("GitHub giới hạn lượt gọi.")
{
    public DateTimeOffset RetryAt => retryAt;
}
public sealed class GitHubPermissionException() : Exception("Không đủ quyền truy cập GitHub.");

public sealed class GitHubClient : IDisposable
{
    // Số node trong các connection tối đa 10 × (30 + 1 + 30 × 1 + 10 + (30 + 10) × 100)
    // = 40 710, dưới 500 000. Chỉ tạo động alias và tên biến.
    public const string WatchFragment = """
        fragment Watched on Repository {
          nameWithOwner url viewerPermission
          pullRequests(first: 30, states: [OPEN], orderBy: {field: UPDATED_AT, direction: DESC}) {
            totalCount
            nodes {
              number title url isDraft createdAt updatedAt mergeable reviewDecision headRefOid
              commits(last: 1) { nodes { commit { ...Build } } }
            }
          }
          newest: pullRequests(first: 1, orderBy: {field: CREATED_AT, direction: DESC}) { nodes { number } }
          defaultBranchRef {
            target { ... on Commit { history(first: 10) { nodes { ...Build } } } }
          }
        }
        fragment Build on Commit {
          oid committedDate
          statusCheckRollup {
            state
            contexts(first: 100) {
              nodes {
                ... on CheckRun { conclusion detailsUrl }
                ... on StatusContext { state targetUrl }
              }
            }
          }
        }
        """;

    public const string CatalogQuery = """
        query Projects($cursor: String) {
          viewer {
            repositories(first: 100, after: $cursor, orderBy: {field: PUSHED_AT, direction: DESC},
              affiliations: [OWNER, COLLABORATOR, ORGANIZATION_MEMBER],
              ownerAffiliations: [OWNER, COLLABORATOR, ORGANIZATION_MEMBER]) {
              nodes { nameWithOwner isArchived }
              pageInfo { hasNextPage endCursor }
            }
          }
        }
        """;

    private static readonly HttpClient Shared = Create(new HttpClientHandler { AllowAutoRedirect = false });
    private readonly HttpClient _http;
    private readonly TimeProvider _clock;
    private DateTimeOffset? _resumeAt;

    public GitHubClient(HttpMessageHandler? handler = null, TimeProvider? clock = null)
    {
        _http = handler == null ? Shared : Create(handler);
        _clock = clock ?? TimeProvider.System;
    }

    private static HttpClient Create(HttpMessageHandler handler)
    {
        if (handler is HttpClientHandler http) http.AllowAutoRedirect = false;
        if (handler is SocketsHttpHandler sockets) sockets.AllowAutoRedirect = false;
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(45) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("MiniDashboard");
        return client;
    }

    public void Dispose()
    {
        if (_http != Shared) _http.Dispose();
    }

    public async Task<IReadOnlyList<Repository>> ReadAsync(GitCredential credential,
        IReadOnlyList<string> names, CancellationToken ct)
    {
        var result = new List<Repository>();
        foreach (var batch in names.Chunk(10))
        {
            var variables = new Dictionary<string, string>();
            var declarations = new List<string>();
            var fields = new List<string>();
            for (int i = 0; i < batch.Length; i++)
            {
                if (!GitHubLinks.IsRepository(batch[i])) throw new ArgumentException();
                var parts = batch[i].Split('/');
                variables[$"owner{i}"] = parts[0];
                variables[$"name{i}"] = parts[1];
                declarations.Add($"$owner{i}: String!, $name{i}: String!");
                fields.Add($"r{i}: repository(owner: $owner{i}, name: $name{i}) {{ ...Watched }}");
            }
            var query = $"query Watch({string.Join(", ", declarations)}) {{ {string.Join(" ", fields)} }} {WatchFragment}";
            using var doc = await SendAsync(credential, query, variables, ct).ConfigureAwait(false);
            result.AddRange(GitHubJson.ReadBatch(doc.RootElement, batch));
        }
        return result;
    }

    public async Task<Catalog> ListAsync(GitCredential credential, CancellationToken ct)
    {
        var names = new List<string>();
        string? cursor = null;
        for (int page = 0; page < 3; page++)
        {
            using var doc = await SendAsync(credential, CatalogQuery, new { cursor }, ct).ConfigureAwait(false);
            var (items, next) = GitHubJson.ReadCatalog(doc.RootElement);
            names.AddRange(items);
            if (next == null) return new(names, false);
            if (next == cursor) throw new JsonException();
            cursor = next;
        }
        return new(names, true);
    }

    private async Task<JsonDocument> SendAsync(GitCredential credential, string query, object variables, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (_resumeAt is { } resume && resume > _clock.GetUtcNow()) throw new GitHubLimitException(resume);
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.github.com/graphql")
        {
            Content = JsonContent.Create(new { query, variables })
        };
        if (request.RequestUri is not { Scheme: "https", Host: "api.github.com", IsDefaultPort: true, UserInfo.Length: 0 })
            throw new InvalidOperationException();
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential.Password);
        using var response = await _http.SendAsync(request, ct).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.Unauthorized) throw new GitHubExpiredException();

        var headers = response.Headers;
        long? Header(string key) => headers.TryGetValues(key, out var values)
            && long.TryParse(values.FirstOrDefault(), out var n) ? n : null;
        var now = _clock.GetUtcNow();
        DateTimeOffset? retry = headers.RetryAfter?.Date;
        if (headers.RetryAfter?.Delta is { } delta) retry = now + delta;
        bool exhausted = Header("X-RateLimit-Remaining") == 0;
        DateTimeOffset Reset()
        {
            var reset = Header("X-RateLimit-Reset") is long seconds and > 0 and <= 253402300799
                ? DateTimeOffset.FromUnixTimeSeconds(seconds) : now;
            if (retry > now && (!exhausted || retry > reset)) return retry.Value;
            return reset > now ? reset : now.AddMinutes(1);
        }

        bool forbidden = response.StatusCode == HttpStatusCode.Forbidden;
        // Có thể vừa dùng hết lượt với một phản hồi hợp lệ. Vẫn dùng dữ liệu này,
        // nhưng kiểm tra trước khi gửi lô kế tiếp, kể cả khi widget được tạo lại.
        if (exhausted || retry != null || response.StatusCode == HttpStatusCode.TooManyRequests)
            _resumeAt = Reset();
        if (response.StatusCode == HttpStatusCode.TooManyRequests || forbidden && (retry != null || exhausted))
            throw new GitHubLimitException(Reset());
        if (!forbidden) response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
        JsonDocument doc;
        try { doc = JsonDocument.Parse(body); }
        catch (JsonException) when (forbidden) { throw new GitHubPermissionException(); }
        if (GitHubJson.IsLimited(doc.RootElement) || forbidden && GitHubJson.IsLimitMessage(doc.RootElement))
        {
            doc.Dispose();
            _resumeAt = Reset();
            throw new GitHubLimitException(_resumeAt.Value);
        }
        if (!forbidden) return doc;
        doc.Dispose();
        throw new GitHubPermissionException();
    }
}
