using System.Linq;
using System.Threading;
using NUnit.Framework;

namespace GitHubWorkflows.Tests;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class ParameterDefaultsEditorTests
{
    [Test]
    public void LoadingTemplateDiscardsPreviousParameters()
    {
        using ParameterDefaultsEditor editor = new(new UiStrings(1033));
        editor.LoadTemplate(new()
        {
            Content = "name: {{first}}",
            ParameterDefaults = new() {new() {Name = "first", Value = "first value"}}
        });

        editor.UpdateParameters("name: {{edited}}");
        editor.LoadTemplate(new()
        {
            Content = "name: {{second}}",
            ParameterDefaults = new() {new() {Name = "second", Value = "second value"}}
        });

        Assert.That(editor.Values.Select(value => value.Name), Is.EqualTo(new[] {"second"}));
        Assert.That(editor.Values.Single().Value, Is.EqualTo("second value"));
    }

    [Test]
    public void UpdatingParametersPreservesConfiguredDefaults()
    {
        string original = "name: {{first}}\nvalue: {{second}}";
        using ParameterDefaultsEditor editor = new(new UiStrings(1033));

        editor.LoadTemplate(new()
        {
            Content = original,
            ParameterDefaults = new()
            {
                new() {Name = "first", Value = "${projectName}"},
                new() {Name = "second", Value = "custom value"}
            }
        });

        editor.UpdateParameters("name: {{first}");
        editor.UpdateParameters("name: {{first}}");
        editor.UpdateParameters("value: {{second}}");

        Assert.That(editor.Values.Select(value => value.Name), Is.EqualTo(new[] {"second"}));
        Assert.That(editor.Values.Single().Value, Is.EqualTo("custom value"));

        editor.UpdateParameters(original);

        Assert.That(editor.Values.Single(value => value.Name == "first").Value, Is.EqualTo("${projectName}"));
    }
}
