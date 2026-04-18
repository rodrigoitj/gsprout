namespace GitSprout;

internal static class CreateCommand
{
    public static int Run()
    {
        var repoRoot = Git.RequireRepoRoot();
        var parent = Directory.GetParent(repoRoot)?.FullName
            ?? throw new InvalidOperationException("Repository has no parent directory.");
        var baseName = new DirectoryInfo(repoRoot).Name;

        Console.Write("Branch name: ");
        var branch = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(branch))
        {
            Console.Error.WriteLine("Branch name required.");
            return 1;
        }

        var folderName = $"{baseName}-{branch.Replace('/', '-')}";
        var targetPath = Path.Combine(parent, folderName);

        if (Directory.Exists(targetPath))
        {
            Console.Error.WriteLine($"Directory already exists: {targetPath}");
            return 1;
        }

        if (Git.LocalBranchExists(branch))
        {
            Console.WriteLine($"Branch '{branch}' exists locally — checking it out.");
            return Report(Git.Run(["worktree", "add", targetPath, branch]), targetPath);
        }

        if (Git.RemoteBranchExists(branch))
        {
            Console.WriteLine($"Branch '{branch}' exists on origin — tracking it.");
            return Report(
                Git.Run(["worktree", "add", "--track", "-b", branch, targetPath, $"origin/{branch}"]),
                targetPath);
        }

        var baseBranch = PickBaseBranch();
        Console.WriteLine($"Creating new branch '{branch}' from '{baseBranch}'.");
        return Report(Git.Run(["worktree", "add", "-b", branch, targetPath, baseBranch]), targetPath);
    }

    private static string PickBaseBranch()
    {
        bool main = Git.LocalBranchExists("main");
        bool master = Git.LocalBranchExists("master");

        if (main && !master) return "main";
        if (master && !main) return "master";
        if (main && master)
        {
            Console.Write("Base branch [main/master] (default: main): ");
            var input = Console.ReadLine()?.Trim();
            return string.IsNullOrWhiteSpace(input) ? "main" : input;
        }

        while (true)
        {
            Console.Write("Base branch (neither 'main' nor 'master' found): ");
            var input = Console.ReadLine()?.Trim();
            if (!string.IsNullOrWhiteSpace(input) && Git.LocalBranchExists(input))
                return input;
            Console.WriteLine("Branch not found locally. Try again.");
        }
    }

    private static int Report(Git.Result r, string path)
    {
        if (r.Code != 0)
        {
            Console.Error.WriteLine(string.IsNullOrWhiteSpace(r.Err) ? r.Out : r.Err);
            return r.Code;
        }
        Console.WriteLine($"✔ Worktree created at: {path}");
        return 0;
    }
}
