using System.Diagnostics;

namespace GitSprout;

internal static class Git
{
    public record Result(int Code, string Out, string Err);

    public record Worktree(string Path, string? Branch);

    public static Result Run(string[] args, string? cwd = null)
    {
        var psi = new ProcessStartInfo("git")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = cwd ?? Environment.CurrentDirectory,
        };
        foreach (var a in args)
            psi.ArgumentList.Add(a);

        using var p =
            Process.Start(psi)
            ?? throw new InvalidOperationException(
                "Failed to start git. Is it installed and in PATH?"
            );

        string so = p.StandardOutput.ReadToEnd();
        string se = p.StandardError.ReadToEnd();
        p.WaitForExit();
        return new Result(p.ExitCode, so, se);
    }

    public static string RequireRepoRoot()
    {
        var r = Run(["rev-parse", "--show-toplevel"]);
        if (r.Code != 0)
            throw new InvalidOperationException("Not inside a git repository.");
        return r.Out.Trim();
    }

    public static bool LocalBranchExists(string name) =>
        Run(["show-ref", "--verify", "--quiet", $"refs/heads/{name}"]).Code == 0;

    public static bool RemoteBranchExists(string name) =>
        Run(["show-ref", "--verify", "--quiet", $"refs/remotes/origin/{name}"]).Code == 0;

    public static List<Worktree> ListWorktrees()
    {
        var r = Run(["worktree", "list", "--porcelain"]);
        if (r.Code != 0)
            throw new InvalidOperationException("Failed to list worktrees: " + r.Err);

        var list = new List<Worktree>();
        string? path = null;
        string? branch = null;

        foreach (var raw in r.Out.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.StartsWith("worktree "))
            {
                if (path != null)
                    list.Add(new Worktree(path, branch));
                path = line["worktree ".Length..].Trim();
                branch = null;
            }
            else if (line.StartsWith("branch "))
            {
                var b = line["branch ".Length..].Trim();
                if (b.StartsWith("refs/heads/"))
                    b = b["refs/heads/".Length..];
                branch = b;
            }
        }
        if (path != null)
            list.Add(new Worktree(path, branch));
        return list;
    }

    public static bool HasUncommittedChanges(string worktreePath)
    {
        var r = Run(["status", "--porcelain"], worktreePath);
        return r.Code == 0 && !string.IsNullOrWhiteSpace(r.Out);
    }

    public static string GetCurrentBranch(string cwd)
    {
        var r = Run(["rev-parse", "--abbrev-ref", "HEAD"], cwd);
        if (r.Code != 0)
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(r.Err) ? r.Out : r.Err);

        var branch = r.Out.Trim();
        if (string.Equals(branch, "HEAD", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Detached HEAD is not supported for update.");

        return branch;
    }

    public static string GuessSourceBranch()
    {
        var r = Run(["symbolic-ref", "--quiet", "--short", "refs/remotes/origin/HEAD"]);
        if (r.Code == 0)
        {
            var value = r.Out.Trim();
            const string prefix = "origin/";
            if (value.StartsWith(prefix, StringComparison.Ordinal))
            {
                var branch = value[prefix.Length..];
                if (!string.IsNullOrWhiteSpace(branch))
                    return branch;
            }
        }

        if (RemoteBranchExists("main") || LocalBranchExists("main"))
            return "main";
        if (RemoteBranchExists("master") || LocalBranchExists("master"))
            return "master";

        throw new InvalidOperationException(
            "Could not guess source branch. Provide it explicitly with: gsprout update <branch> <source-branch>"
        );
    }
}
