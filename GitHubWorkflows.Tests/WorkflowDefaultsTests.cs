using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using NUnit.Framework;

namespace GitHubWorkflows.Tests;

[TestFixture]
public sealed class WorkflowDefaultsTests
{
    [Test]
    public void ContextProvidesRepositoryRelativePaths()
    {
        string root = Path.Combine(Path.GetTempPath(), "ExampleRepository");
        string projectPath = Path.Combine(root, "Application", "Application.csproj");
        string solutionPath = Path.Combine(root, "Example.sln");
        Dictionary<string, string> context = WorkflowContext.Create(root, projectPath, solutionPath);

        Assert.Multiple(() =>
        {
            Assert.That(context["projectName"], Is.EqualTo("Application"));
            Assert.That(context["projectPath"], Is.EqualTo("Application/Application.csproj"));
            Assert.That(context["projectDirectory"], Is.EqualTo("Application"));
            Assert.That(context["solutionName"], Is.EqualTo("Example"));
            Assert.That(context["solutionPath"], Is.EqualTo("Example.sln"));
            Assert.That(context["solutionDirectory"], Is.EqualTo("."));
            Assert.That(context["repositoryName"], Is.EqualTo("ExampleRepository"));
        });
    }

    [Test]
    public void ContextLeavesMissingAndOutsidePathsEmpty()
    {
        string root = Path.Combine(Path.GetTempPath(), "ExampleRepository");
        string solutionPath = Path.Combine(Path.GetTempPath(), "Outside.sln");
        Dictionary<string, string> context = WorkflowContext.Create(root, null, solutionPath);

        Assert.Multiple(() =>
        {
            Assert.That(context["projectName"], Is.Empty);
            Assert.That(context["projectPath"], Is.Empty);
            Assert.That(context["projectDirectory"], Is.Empty);
            Assert.That(context["solutionPath"], Is.Empty);
            Assert.That(context["solutionDirectory"], Is.Empty);
        });
    }

    [Test]
    public void DefaultsSurviveSerializationAndOldTemplatesRemainCompatible()
    {
        XmlSerializer serializer = new(typeof(WorkflowTemplate));
        WorkflowTemplate template = new()
        {
            Name = "Build", FileName = "main.yml", Content = "name: {{name}}",
            ParameterDefaults = new() {new() {Name = "name", Value = "${projectName}"}}
        };

        using StringWriter writer = new();
        serializer.Serialize(writer, template);
        using StringReader reader = new(writer.ToString());
        WorkflowTemplate restored = (WorkflowTemplate) serializer.Deserialize(reader);
        using StringReader oldReader = new("<WorkflowTemplate><Name>Old</Name><Content>name: Old</Content><FileName>old.yml</FileName></WorkflowTemplate>");
        WorkflowTemplate old = (WorkflowTemplate) serializer.Deserialize(oldReader);

        Assert.Multiple(() =>
        {
            Assert.That(restored.ParameterDefaults[0].Name, Is.EqualTo("name"));
            Assert.That(restored.ParameterDefaults[0].Value, Is.EqualTo("${projectName}"));
            Assert.That(old.ParameterDefaults, Is.Empty);
        });
    }

    [TestCase("fixed value", "fixed value")]
    [TestCase("${projectName}", "Application")]
    [TestCase("${projectDirectory}/${projectName}.Tests.csproj", "App/Application.Tests.csproj")]
    [TestCase("${unknown}", "")]
    [TestCase("${solutionName}/build", "")]
    public void ResolveDefaultUsesConfiguredExpression(string expression, string expected)
    {
        WorkflowTemplate template = new()
        {
            ParameterDefaults = new() {new() {Name = "custom", Value = expression}}
        };

        Dictionary<string, string> context = new()
        {
            ["projectName"] = "Application",
            ["projectDirectory"] = "App",
            ["solutionName"] = ""
        };

        Assert.Multiple(() =>
        {
            Assert.That(TemplateStore.ResolveDefault(template, "custom", context), Is.EqualTo(expected));
            Assert.That(TemplateStore.ResolveDefault(template, "other", context), Is.Empty);
        });
    }
}
