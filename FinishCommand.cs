namespace GitSprout;

internal static class FinishCommand
{
    public static int Run(string worktreePath)
    {
        var fullPath = Path.GetFullPath(worktreePath);

        if (!Directory.Exists(fullPath))
        {
            Console.Error.WriteLine($"Directory not found: {fullPath}");
            return 1;
        }

        // Resolve worktree info
        Git.RequireRepoRoot();
        var worktrees = Git.ListWorktrees();
        var wt = worktrees.FirstOrDefault(w =>
            string.Equals(
                Path.GetFullPath(w.Path),
                fullPath,
                StringComparison.OrdinalIgnoreCase
            )
        );

        if (wt is null)
        {
            Console.Error.WriteLine($"No git worktree found at: {fullPath}");
            return 1;
        }

        var worktreeBranch = wt.Branch ?? Git.GetCurrentBranch(fullPath);

        // Guard: must not be run from inside the worktree
        var currentDir = Path.GetFullPath(Environment.CurrentDirectory);
        if (
            currentDir.StartsWith(
                fullPath + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase
            )
            || string.Equals(currentDir, fullPath, StringComparison.OrdinalIgnoreCase)
        )
        {
            Console.Error.WriteLine(
                "Run 'gsprout finish' from outside the worktree directory."
            );
            return 1;
        }

        // Guard: no uncommitted changes in worktree
        if (Git.HasUncommittedChanges(fullPath))
        {
            Console.Error.WriteLine(
                $"Worktree at '{fullPath}' has uncommitted changes. Commit or stash before finishing."
            );
            return 1;
        }

        var sourceBranch = Git.GuessSourceBranch();
        Console.WriteLine($"Source branch: {sourceBranch}");
        Console.WriteLine($"Worktree branch: {worktreeBranch}");

        // 1. Fetch + update source branch in the main worktree
        var mainWt = worktrees.First();
        Console.WriteLine($"Pulling latest '{sourceBranch}' from origin...");

        var fetch = Git.Run(["fetch", "origin", sourceBranch], mainWt.Path);
        if (fetch.Code != 0)
        {
            Console.Error.WriteLine(string.IsNullOrWhiteSpace(fetch.Err) ? fetch.Out : fetch.Err);
            return fetch.Code;
        }

        // Fast-forward the local source branch
        var ffSource = Git.Run(
            ["fetch", "origin", $"{sourceBranch}:{sourceBranch}"],
            mainWt.Path
        );
        if (ffSource.Code != 0)
        {
            Console.Error.WriteLine(
                $"Failed to update local '{sourceBranch}' — it may have diverged from origin."
            );
            Console.Error.WriteLine(string.IsNullOrWhiteSpace(ffSource.Err) ? ffSource.Out : ffSource.Err);
            return ffSource.Code;
        }
        Console.WriteLine($"✔ Updated local '{sourceBranch}' from origin.");

        // 2. Merge source branch into worktree branch (inside the worktree)
        Console.WriteLine($"Merging '{sourceBranch}' into '{worktreeBranch}'...");
        var mergeIntoWorktree = Git.Run(["merge", "--no-edit", sourceBranch], fullPath);
        if (mergeIntoWorktree.Code != 0)
        {
            Console.Error.WriteLine("Merge conflict detected. Aborting merge.");
            Git.Run(["merge", "--abort"], fullPath);
            return mergeIntoWorktree.Code;
        }
        Console.WriteLine($"✔ Merged '{sourceBranch}' into '{worktreeBranch}'.");

        // 3. Merge worktree branch back into source branch (switch to source in main worktree)
        var mainBranch = mainWt.Branch ?? Git.GetCurrentBranch(mainWt.Path);
        bool switchedBranch = false;

        if (!string.Equals(mainBranch, sourceBranch, StringComparison.OrdinalIgnoreCase))
        {
            var switchR = Git.Run(["checkout", sourceBranch], mainWt.Path);
            if (switchR.Code != 0)
            {
                Console.Error.WriteLine(
                    $"Failed to switch to '{sourceBranch}' in main worktree: {switchR.Err}"
                );
                return switchR.Code;
            }
            switchedBranch = true;
        }

        Console.WriteLine($"Merging '{worktreeBranch}' into '{sourceBranch}'...");
        var mergeIntoSource = Git.Run(["merge", "--no-edit", worktreeBranch], mainWt.Path);
        if (mergeIntoSource.Code != 0)
        {
            Console.Error.WriteLine("Merge conflict detected. Aborting merge.");
            Git.Run(["merge", "--abort"], mainWt.Path);
            if (switchedBranch)
                Git.Run(["checkout", mainBranch], mainWt.Path);
            return mergeIntoSource.Code;
        }
        Console.WriteLine($"✔ Merged '{worktreeBranch}' into '{sourceBranch}'.");

        // 4. Remove worktree and delete branch
        var removeWt = Git.Run(["worktree", "remove", "--force", fullPath], mainWt.Path);
        if (removeWt.Code != 0)
        {
            Console.Error.WriteLine(
                string.IsNullOrWhiteSpace(removeWt.Err) ? removeWt.Out : removeWt.Err
            );
            return removeWt.Code;
        }
        Console.WriteLine($"✔ Removed worktree: {fullPath}");

        if (Directory.Exists(fullPath))
        {
            try
            {
                Directory.Delete(fullPath, recursive: true);
                Console.WriteLine($"✔ Deleted directory: {fullPath}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Warning: could not delete directory '{fullPath}': {ex.Message}");
            }
        }

        var deleteBranch = Git.Run(["branch", "-D", worktreeBranch], mainWt.Path);
        if (deleteBranch.Code != 0)
        {
            Console.Error.WriteLine(
                $"Warning: failed to delete branch '{worktreeBranch}': {deleteBranch.Err}"
            );
        }
        else
        {
            Console.WriteLine($"✔ Deleted branch: {worktreeBranch}");
        }

        // 5. Push source branch to remote
        Console.WriteLine($"Pushing '{sourceBranch}' to origin...");
        var push = Git.Run(["push", "origin", sourceBranch], mainWt.Path);
        if (push.Code != 0)
        {
            Console.Error.WriteLine(string.IsNullOrWhiteSpace(push.Err) ? push.Out : push.Err);
            return push.Code;
        }
        Console.WriteLine($"✔ Pushed '{sourceBranch}' to origin.");

        return 0;
    }
}
