using GitSprout;

try
{
    return args switch
    {
        [] => CreateCommand.Run(),
        ["-h" or "--help" or "help"] => Help(),
        ["remove", var name] => RemoveCommand.Run(name),
        ["update"] => UpdateCommand.RunCurrentWorktree(),
        ["update", var branch, var sourceBranch] => UpdateCommand.Run(branch, sourceBranch),
        ["finish", var path] => FinishCommand.Run(path),
        ["remove", ..] => Usage("gsprout remove <branch>"),
        ["update", ..] => Usage("gsprout update | gsprout update <branch> <source-branch>"),
        ["finish", ..] => Usage("gsprout finish <path>"),
        _ => Usage(
            "gsprout | gsprout remove <branch> | gsprout update | gsprout update <branch> <source-branch> | gsprout finish <path>"
        ),
    };
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}

static int Help()
{
    Console.WriteLine("Git Sprout - git worktree helper");
    Console.WriteLine();
    Console.WriteLine("Usage:");
    Console.WriteLine("  gsprout                 Create a new worktree (interactive)");
    Console.WriteLine("  gsprout remove <n>      Remove a worktree and delete its branch");
    Console.WriteLine(
        "  gsprout update          Update current worktree from guessed source branch"
    );
    Console.WriteLine("  gsprout update <b> <s>  Update a worktree branch from source branch");
    Console.WriteLine(
        "  gsprout finish <path>   Merge worktree back into source, clean up, and push"
    );
    return 0;
}

static int Usage(string msg)
{
    Console.Error.WriteLine($"Usage: {msg}");
    return 1;
}
