namespace MiniDashboard.Widgets.GitHubWatch;

public static class GitHubWatchRules
{
    private const int KeptFailures = 20;

    public static bool Ready(string permission, PullRequest pr) =>
        permission is "WRITE" or "MAINTAIN" or "ADMIN" && !pr.IsDraft
        && pr.Mergeable != "CONFLICTING" && pr.Build is null or { State: "SUCCESS" }
        && pr.ReviewDecision is not ("CHANGES_REQUESTED" or "REVIEW_REQUIRED");

    public static WatchUpdate Evaluate(WatchState previous, IEnumerable<Repository> rows, bool notifyPr, bool notifyBuild)
    {
        var marks = new Dictionary<string, RepoMark>(previous.Marks);
        var notices = new List<WatchNotice>();
        bool changed = false;
        foreach (var repo in rows)
        {
            if (repo.Error != null || !previous.Repositories.Contains(repo.Key)) continue;
            bool known = marks.TryGetValue(repo.Key, out var before);
            before ??= new();
            // Tính cả PR đã đóng hoặc nằm ngoài 30 dòng đầu: PR cũ mở lại hay vừa cập nhật không phải PR mới.
            int max = Math.Max(before.HighestNumber, repo.NewestNumber);
            var branch = new HashSet<string>(before.BranchFailures);
            var prs = new Dictionary<int, HashSet<string>>(before.PrFailures);
            var seen = new HashSet<string>(branch);
            foreach (var failures in prs.Values) seen.UnionWith(failures);
            bool dirty = !known;

            void Check(BuildInfo? build, int? number)
            {
                if (build is not { Failed: true, Oid.Length: > 0 }) return;
                if (number is int n)
                {
                    if (prs.TryGetValue(n, out var old) && old.Contains(build.Oid)) return;
                    prs[n] = Recent([.. old ?? [], build.Oid]);
                }
                else if (!branch.Add(build.Oid)) return;

                dirty = true;
                if (seen.Add(build.Oid) && known && notifyBuild)
                {
                    string label = number == null ? "nhánh mặc định" : $"PR #{number}";
                    notices.Add(new(true, $"{repo.Name} · Build lỗi ở {label}", build.Url));
                }
            }

            Check(repo.Build, null);
            foreach (var pr in repo.Pulls)
            {
                max = Math.Max(max, pr.Number);
                if (known && notifyPr && pr.Number > before.HighestNumber)
                    notices.Add(new(false, $"{repo.Name} · PR mới #{pr.Number} {pr.Title}", pr.Url));
                Check(pr.Build, pr.Number);
            }

            // Chỉ biết chắc PR đã đóng khi nhận đủ toàn bộ danh sách đang mở.
            if (repo.TotalCount == repo.Pulls.Count)
            {
                var open = repo.Pulls.Select(p => p.Number).ToHashSet();
                foreach (var closed in prs.Keys.Where(n => !open.Contains(n)).ToArray())
                    dirty |= prs.Remove(closed);
            }
            if (!dirty && max == before.HighestNumber) continue;
            marks[repo.Key] = new RepoMark { HighestNumber = max, BranchFailures = Recent(branch), PrFailures = prs };
            changed = true;
        }
        return new(changed ? previous with { Marks = marks } : previous,
            notices.OrderByDescending(n => n.IsFailure).ToArray());
    }

    /// <summary>Chỉ giữ các commit báo gần nhất để dữ liệu lưu không phình mãi.</summary>
    private static HashSet<string> Recent(HashSet<string> oids) =>
        oids.Count <= KeptFailures ? oids : [.. oids.Skip(oids.Count - KeptFailures)];
}
