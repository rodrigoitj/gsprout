namespace GitSprout;

internal static class UpdateCommand
{
    public static int RunCurrentWorktree()
    {
        Git.RequireRepoRoot();

        var currentDir = Path.GetFullPath(Environment.CurrentDirectory);
        var wt = FindCurrentWorktree(currentDir);
        if (wt is null)
        {
            Console.Error.WriteLine("Current directory is not inside a git worktree.");
            return 1;
        }

        var branch = wt.Branch ?? Git.GetCurrentBranch(wt.Path);
        var sourceBranch = Git.GuessSourceBranch();
        Console.WriteLine($"Using source branch: {sourceBranch}");

        return Update(wt.Path, branch, sourceBranch);
    }

    public static int Run(string branch, string sourceBranch)
    {
        Git.RequireRepoRoot();

        var wt = Git.ListWorktrees().FirstOrDefault(w => w.Branch == branch);
        if (wt is null)
        {
            Console.Error.WriteLine($"No worktree found for branch '{branch}'.");
            return 1;
        }

        return Update(wt.Path, branch, sourceBranch);
    }

    private static int Update(string worktreePath, string branch, string sourceBranch)
    {
        if (string.IsNullOrWhiteSpace(sourceBranch))
        {
            Console.Error.WriteLine("Source branch is required.");
            return 1;
        }

        if (Git.HasUncommittedChanges(worktreePath))
        {
            Console.Error.WriteLine(
                $"Worktree at '{worktreePath}' has uncommitted changes. Commit or stash before updating."
            );
            return 1;
        }

        var pull = Git.Run(["pull", "--rebase", "origin", sourceBranch], worktreePath);
        if (pull.Code != 0)
        {
            Console.Error.WriteLine(string.IsNullOrWhiteSpace(pull.Err) ? pull.Out : pull.Err);
            return pull.Code;
        }

        Console.WriteLine($"✔ Updated '{branch}' from 'origin/{sourceBranch}' in: {worktreePath}");
        return 0;
    }

    private static Git.Worktree? FindCurrentWorktree(string currentDir)
    {
        var normalizedCurrent = NormalizePath(currentDir);

        return Git.ListWorktrees()
            .OrderByDescending(w => NormalizePath(w.Path).Length)
            .FirstOrDefault(w => IsPathInside(normalizedCurrent, NormalizePath(w.Path)));
    }

    private static string NormalizePath(string path) =>
        Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    private static bool IsPathInside(string currentPath, string worktreePath)
    {
        if (string.Equals(currentPath, worktreePath, StringComparison.OrdinalIgnoreCase))
            return true;

        var prefix = worktreePath + Path.DirectorySeparatorChar;
        return currentPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }
}
