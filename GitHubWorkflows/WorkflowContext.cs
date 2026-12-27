using System;
using System.Collections.Generic;
using System.IO;

namespace GitHubWorkflows;

internal static class WorkflowContext
{
    internal static readonly string[] VariableNames =
    {
        "projectName", "projectPath", "projectDirectory", "solutionName", "solutionPath", "solutionDirectory",
        "repositoryName"
    };

    internal static Dictionary<string, string> Create(string repositoryRoot, string projectPath, string solutionPath)
    {
        string root = Path.GetFullPath(repositoryRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        return new(StringComparer.Ordinal)
        {
            ["projectName"] = Path.GetFileNameWithoutExtension(projectPath) ?? "",
            ["projectPath"] = GetRelativePath(root, projectPath),
            ["projectDirectory"] = GetRelativePath(root, Path.GetDirectoryName(projectPath)),
            ["solutionName"] = Path.GetFileNameWithoutExtension(solutionPath) ?? "",
            ["solutionPath"] = GetRelativePath(root, solutionPath),
            ["solutionDirectory"] = GetRelativePath(root, Path.GetDirectoryName(solutionPath)),
            ["repositoryName"] = Path.GetFileName(root)
        };
    }

    private static string GetRelativePath(string root, string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return "";
        }

        string fullPath = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        if (string.Equals(root, fullPath, StringComparison.OrdinalIgnoreCase))
        {
            return ".";
        }

        string prefix = root + Path.DirectorySeparatorChar;

        return fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? fullPath.Substring(prefix.Length).Replace('\\', '/')
            : "";
    }
}