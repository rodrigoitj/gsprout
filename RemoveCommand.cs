namespace GitSprout;

internal static class RemoveCommand
{
    public static int Run(string branch)
    {
        Git.RequireRepoRoot();

        var wt = Git.ListWorktrees().FirstOrDefault(w => w.Branch == branch);
        if (wt is null)
        {
            Console.Error.WriteLine($"No worktree found for branch '{branch}'.");
            return 1;
        }

        bool force = false;
        if (Git.HasUncommittedChanges(wt.Path))
        {
            Console.WriteLine($"⚠ Worktree at '{wt.Path}' has uncommitted changes.");
            Console.Write("Remove anyway? (y/N): ");
            var ans = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (ans != "y" && ans != "yes")
            {
                Console.WriteLine("Aborted.");
                return 1;
            }
            force = true;
        }

        var removeArgs = new List<string> { "worktree", "remove" };
        if (force) removeArgs.Add("--force");
        removeArgs.Add(wt.Path);

        var r1 = Git.Run(removeArgs.ToArray());
        if (r1.Code != 0)
        {
            Console.Error.WriteLine(string.IsNullOrWhiteSpace(r1.Err) ? r1.Out : r1.Err);
            return r1.Code;
        }
        Console.WriteLine($"✔ Removed worktree: {wt.Path}");

        var r2 = Git.Run(["branch", "-D", branch]);
        if (r2.Code != 0)
        {
            Console.Error.WriteLine($"Warning: failed to delete branch '{branch}': {r2.Err}");
            return r2.Code;
        }
        Console.WriteLine($"✔ Deleted branch: {branch}");
        return 0;
    }
}
