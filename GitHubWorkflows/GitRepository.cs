using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GitHubWorkflows;

internal static class GitRepository
{
    internal static string FindWorkflowRoot(string directory, string solutionDirectory)
    {
        string root = FindRoot(directory);

        if (root != null)
        {
            return root;
        }

        if (string.IsNullOrEmpty(solutionDirectory))
        {
            return directory;
        }

        if (string.Equals(Path.GetFullPath(directory), Path.GetFullPath(solutionDirectory),
                StringComparison.OrdinalIgnoreCase))
        {
            return solutionDirectory;
        }

        return FindRoot(solutionDirectory) ?? solutionDirectory;
    }

    internal static Uri GetGitHubUri(string directory)
    {
        string remote = RunGit(directory, "remote get-url origin");
        Match ssh = Regex.Match(remote, @"^(?:git@)?github\.com:(?<path>[^\s]+)$", RegexOptions.IgnoreCase);

        if (ssh.Success)
        {
            remote = "https://github.com/" + ssh.Groups["path"].Value;
        }

        if (!Uri.TryCreate(remote, UriKind.Absolute, out Uri uri) ||
            !string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase) ||
            (uri.Scheme != "https" && uri.Scheme != "http" && uri.Scheme != "ssh"))
        {
            throw new WorkflowException("OriginNotGitHub", "The origin remote is not a GitHub repository.");
        }

        string path = uri.AbsolutePath.Trim('/');

        if (path.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
        {
            path = path.Substring(0, path.Length - 4);
        }

        if (!Regex.IsMatch(path, @"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$"))
        {
            throw new WorkflowException("InvalidRepositoryPath", "The GitHub repository path is invalid.");
        }

        return new("https://github.com/" + path);
    }

    private static string FindRoot(string directory)
    {
        return RunGit(directory, "rev-parse --show-toplevel", true);
    }

    private static string RunGit(string directory, string arguments, bool allowMissingRepository = false)
    {
        ProcessStartInfo startInfo = new("git", arguments)
        {
            WorkingDirectory = directory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        if (allowMissingRepository)
        {
            startInfo.EnvironmentVariables["LC_ALL"] = "C";
        }

        using Process process = Process.Start(startInfo);
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();

        if (!process.WaitForExit(5000))
        {
            process.Kill();

            throw new WorkflowException("GitTimeout", "Git did not respond within five seconds.");
        }

        if (process.ExitCode != 0)
        {
            string message = error.GetAwaiter().GetResult().Trim();

            if (allowMissingRepository && process.ExitCode == 128 && message.Contains("not a git repository"))
            {
                return null;
            }

            throw new InvalidOperationException(message);
        }

        return output.GetAwaiter().GetResult().Trim();
    }
}