using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GitHubWorkflows;

internal sealed class CreateWorkflowForm : Form
{
    private readonly ComboBox templateBox = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly IReadOnlyDictionary<string, string> context;
    private readonly Dictionary<string, TextBox> inputs = new();
    private readonly TableLayoutPanel fields = new() { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true };

    internal WorkflowTemplate Template => (WorkflowTemplate) templateBox.SelectedItem;

    internal Dictionary<string, string> Values => inputs.ToDictionary(pair => pair.Key, pair => pair.Value.Text.Trim());

    internal CreateWorkflowForm(List<WorkflowTemplate> templates, UiStrings strings, IReadOnlyDictionary<string, string> context)
    {
        this.context = context;
        Text = strings["AddWorkflowTitle"];
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(620, 420);
        MinimumSize = new Size(500, 300);
        AutoScaleMode = AutoScaleMode.Dpi;

        TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = strings["WorkflowTemplate"], AutoSize = true });
        templateBox.DisplayMember = nameof(WorkflowTemplate.Name);
        templateBox.Items.AddRange(templates.Cast<object>().ToArray());
        if (templates.Count > 0)
        {
            templateBox.SelectedIndex = 0;
        }

        layout.Controls.Add(templateBox);

        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        layout.Controls.Add(fields);

        FlowLayoutPanel footer = new()
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };

        Button create = new() { Text = strings["Create"], AutoSize = true, Enabled = templates.Count > 0, TabIndex = 0 };
        Button cancel = new() { Text = strings["Cancel"], AutoSize = true, DialogResult = DialogResult.Cancel, TabIndex = 1 };
        footer.Controls.AddRange(new Control[] {cancel, create});
        layout.Controls.Add(footer);
        Controls.Add(layout);
        AcceptButton = create;
        CancelButton = cancel;

        templateBox.SelectedIndexChanged += (_, _) => RefreshFields();
        fields.SizeChanged += (_, _) => UpdateFieldLabelWidths();
        create.Click += (_, _) =>
        {
            if (inputs.Values.Any(input => string.IsNullOrWhiteSpace(input.Text)))
            {
                MessageBox.Show(this, strings["RequiredParameters"], Text);

                return;
            }

            DialogResult = DialogResult.OK;
        };

        RefreshFields();
    }

    private void RefreshFields()
    {
        fields.SuspendLayout();

        foreach (Control control in fields.Controls.Cast<Control>().ToArray())
        {
            control.Dispose();
        }

        fields.RowStyles.Clear();
        inputs.Clear();

        string[] keys = TemplateStore.GetParameters(Template?.Content);

        fields.RowCount = keys.Length + 1;

        for (int row = 0; row < keys.Length; row++)
        {
            string key = keys[row];
            TextBox input = new()
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Text = TemplateStore.ResolveDefault(Template, key, context)
            };
            Label label = new() { Text = key.Replace('_', ' '), AutoSize = true, Anchor = AnchorStyles.Left };
            fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fields.Controls.Add(label, 0, row);
            fields.Controls.Add(input, 1, row);
            inputs.Add(key, input);
        }

        fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        UpdateFieldLabelWidths();
        fields.ResumeLayout();
    }

    private void UpdateFieldLabelWidths()
    {
        int width = (int) (fields.ClientSize.Width * 0.35);

        foreach (Label label in fields.Controls.OfType<Label>())
        {
            label.MaximumSize = new(Math.Max(1, width - label.Margin.Horizontal), 0);
        }
    }
}

