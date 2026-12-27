using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace GitHubWorkflows.Tests;

[TestFixture]
public sealed class TemplateStoreTests
{
    [TestCase("main.yml")]
    [TestCase("release.yaml")]
    public void ValidateAcceptsWorkflowFileName(string fileName)
    {
        WorkflowTemplate template = new() {Name = "Build", FileName = fileName, Content = "name: Build"};

        Assert.DoesNotThrow(() => TemplateStore.Validate(template));
    }

    [TestCase("../main.yml")]
    [TestCase("main.txt")]
    [TestCase("")]
    public void ValidateRejectsInvalidWorkflowFileName(string fileName)
    {
        WorkflowTemplate template = new() {Name = "Build", FileName = fileName, Content = "name: Build"};

        Assert.That(() => TemplateStore.Validate(template), Throws.TypeOf<WorkflowException>());
    }

    [Test]
    public void WriteResolvesParametersAndPreservesGitHubExpressions()
    {
        string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        WorkflowTemplate template = new()
        {
            Name = "Build",
            FileName = "main.yml",
            Content = "name: {{name}}\r\nquoted: \"{{name}}\"\r\ncount: {{count}}\r\nrun: ${{ github.ref }}\r\n"
        };

        Dictionary<string, string> values = new() {["name"] = "Developer's build", ["count"] = "42"};
        Directory.CreateDirectory(root);

        try
        {
            string path = TemplateStore.Write(root, template, values);

            Assert.That(path, Is.EqualTo(Path.Combine(root, ".github", "workflows", "main.yml")));

            Assert.That(File.ReadAllText(path),
                Is.EqualTo("name: Developer's build\nquoted: \"Developer's build\"\ncount: 42\nrun: ${{ github.ref }}\n"));

            Assert.That(() => TemplateStore.Write(root, template, values), Throws.TypeOf<WorkflowException>());
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}