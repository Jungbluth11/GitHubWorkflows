using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;

namespace GitHubWorkflows.Tests;

[TestFixture]
public sealed class GitRepositoryTests
{
    [Test]
    public void WorkflowUsesSolutionDirectoryBeforeRepositoryInitialization()
    {
        string solutionDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string projectDirectory = Path.Combine(solutionDirectory, "Application");
        Directory.CreateDirectory(projectDirectory);

        try
        {
            string root = GitRepository.FindWorkflowRoot(projectDirectory, solutionDirectory);
            WorkflowTemplate template = new() { Name = "Build", FileName = "main.yml", Content = "name: Build" };
            string path = TemplateStore.Write(root, template, new());
            Dictionary<string, string> context = WorkflowContext.Create(root, Path.Combine(projectDirectory, "Application.csproj"),
                Path.Combine(solutionDirectory, "Example.sln"));

            Assert.Multiple(() =>
            {
                Assert.That(root, Is.EqualTo(solutionDirectory));
                Assert.That(path, Is.EqualTo(Path.Combine(solutionDirectory, ".github", "workflows", "main.yml")));
                Assert.That(File.Exists(path), Is.True);
                Assert.That(context["projectPath"], Is.EqualTo("Application/Application.csproj"));
                Assert.That(GitRepository.FindWorkflowRoot(projectDirectory, null), Is.EqualTo(projectDirectory));
                Assert.That(Directory.Exists(Path.Combine(solutionDirectory, ".git")), Is.False);
            });
        }
        finally
        {
            Directory.Delete(solutionDirectory, true);
        }
    }

    [Test]
    public void WorkflowUsesRepositoryRootAfterInitialization()
    {
        string repositoryDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string solutionDirectory = Path.Combine(repositoryDirectory, "Solution");
        string projectDirectory = Path.Combine(solutionDirectory, "Application");
        Directory.CreateDirectory(projectDirectory);

        try
        {
            ProcessStartInfo startInfo = new("git", "init --quiet")
            {
                WorkingDirectory = repositoryDirectory,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (Process process = Process.Start(startInfo))
            {
                Assert.That(process.WaitForExit(5000), Is.True);
                Assert.That(process.ExitCode, Is.Zero);
            }

            string root = GitRepository.FindWorkflowRoot(projectDirectory, solutionDirectory);

            Assert.That(Path.GetFullPath(root), Is.EqualTo(repositoryDirectory).IgnoreCase);
        }
        finally
        {
            Directory.Delete(repositoryDirectory, true);
        }
    }
}
