using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using NUnit.Framework;

namespace GitHubWorkflows.Tests;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class TemplatesFormTests
{
    [Test]
    public void EditingYamlDoesNotSubmitDialogOrRegenerateParameters()
    {
        List<WorkflowTemplate> templates = new()
        {
            new() { Name = "Build", FileName = "main.yml", Content = "name: {{original}}" }
        };

        using TemplatesForm form = new(templates, new UiStrings(1033));
        TextBox yaml = GetControls(form).OfType<TextBox>().Single(box => box.Multiline);
        ParameterDefaultsEditor editor = GetControls(form).OfType<ParameterDefaultsEditor>().Single();
        yaml.Text = "name: {{changed}}\r\n";

        Assert.Multiple(() =>
        {
            Assert.That(yaml.AcceptsReturn, Is.True);
            Assert.That(form.AcceptButton, Is.Null);
            Assert.That(form.DialogResult, Is.EqualTo(DialogResult.None));
            Assert.That(GetControls(editor).OfType<Label>().Any(label => label.Text == "original"), Is.True);
            Assert.That(GetControls(editor).OfType<Label>().Any(label => label.Text == "changed"), Is.False);
        });

        editor.UpdateParameters(yaml.Text);

        Assert.That(GetControls(editor).OfType<Label>().Any(label => label.Text == "changed"), Is.True);
    }

    private static IEnumerable<Control> GetControls(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;

            foreach (Control descendant in GetControls(child))
            {
                yield return descendant;
            }
        }
    }
}
