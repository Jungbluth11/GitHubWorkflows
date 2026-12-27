using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GitHubWorkflows;

internal sealed class ParameterDefaultsEditor : UserControl
{
    private readonly Dictionary<string, ComboBox> inputs = new();
    private readonly Dictionary<string, string> draftValues = new();
    private readonly Label help;
    private readonly TableLayoutPanel fields = new() {Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true};
    private readonly UiStrings strings;

    private bool rebuildingFields;
    private bool updatingLabelWidths;
    private string[] parameterNames = Array.Empty<string>();

    internal List<WorkflowParameterDefault> Values
    {
        get
        {
            List<WorkflowParameterDefault> values = new();

            foreach (KeyValuePair<string, ComboBox> pair in inputs)
            {
                if (!string.IsNullOrWhiteSpace(pair.Value.Text))
                {
                    values.Add(new() {Name = pair.Key, Value = pair.Value.Text});
                }
            }

            return values;
        }
    }

    internal ParameterDefaultsEditor(UiStrings strings)
    {
        this.strings = strings;
        Dock = DockStyle.Fill;

        TableLayoutPanel layout = new() {Dock = DockStyle.Fill, ColumnCount = 1};
        layout.RowStyles.Add(new(SizeType.AutoSize));
        layout.RowStyles.Add(new(SizeType.AutoSize));
        layout.RowStyles.Add(new(SizeType.Percent, 100));

        Label title = new() {Text = strings["ParameterDefaults"], AutoSize = true, Font = new(Font, FontStyle.Bold)};
        help = new() {Text = strings["GenerateParametersHelp"] + " " + strings["DefaultsHelp"], AutoSize = true};
        layout.Controls.Add(title);
        layout.Controls.Add(help);
        layout.SizeChanged += OnLayoutSizeChanged;

        fields.ColumnStyles.Add(new(SizeType.Percent, 35));
        fields.ColumnStyles.Add(new(SizeType.Percent, 65));
        fields.SizeChanged += OnFieldsSizeChanged;
        layout.Controls.Add(fields);
        Controls.Add(layout);
        LoadTemplate(null);
    }

    private void OnFieldsSizeChanged(object sender, EventArgs e)
    {
        UpdateLabelWidths();
    }

    private void OnLayoutSizeChanged(object sender, EventArgs e)
    {
        Control container = (Control)sender;

        help.MaximumSize = new(
            Math.Max(1, container.ClientSize.Width - container.Padding.Horizontal - help.Margin.Horizontal), 0);
    }

    internal void LoadTemplate(WorkflowTemplate template)
    {
        draftValues.Clear();

        if (template?.ParameterDefaults != null)
        {
            foreach (WorkflowParameterDefault value in template.ParameterDefaults)
            {
                draftValues[value.Name] = value.Value;
            }
        }

        Enabled = template != null;
        RebuildFields(TemplateStore.GetParameters(template?.Content));
    }

    internal void UpdateParameters(string content)
    {
        if (rebuildingFields || IsDisposed || Disposing)
        {
            return;
        }

        string[] keys = TemplateStore.GetParameters(content);

        if (keys.SequenceEqual(parameterNames))
        {
            return;
        }

        foreach (KeyValuePair<string, ComboBox> input in inputs)
        {
            draftValues[input.Key] = input.Value.Text;
        }

        RebuildFields(keys);
    }

    private void RebuildFields(string[] keys)
    {
        rebuildingFields = true;
        fields.SuspendLayout();

        try
        {
            Control[] oldControls = fields.Controls.Cast<Control>().ToArray();
            fields.Controls.Clear();
            inputs.Clear();

            foreach (Control control in oldControls)
            {
                control.Dispose();
            }

            fields.RowStyles.Clear();
            parameterNames = keys;
            fields.RowCount = keys.Length + 2;
            fields.RowStyles.Add(new(SizeType.AutoSize));
            fields.Controls.Add(new Label {Text = strings["Parameter"], AutoSize = true}, 0, 0);
            fields.Controls.Add(new Label {Text = strings["DefaultValue"], AutoSize = true}, 1, 0);

            for (int row = 0; row < keys.Length; row++)
            {
                string key = keys[row];

                ComboBox input = new() {Anchor = AnchorStyles.Left | AnchorStyles.Right, DropDownStyle = ComboBoxStyle.DropDown};

                foreach (string name in WorkflowContext.VariableNames)
                {
                    input.Items.Add("${" + name + "}");
                }

                input.Text = draftValues.TryGetValue(key, out string value) ? value : "";
                Label label = new() {Text = key, AutoSize = true, Anchor = AnchorStyles.Left};
                fields.RowStyles.Add(new(SizeType.AutoSize));
                fields.Controls.Add(label, 0, row + 1);
                fields.Controls.Add(input, 1, row + 1);
                inputs.Add(key, input);
            }

            fields.RowStyles.Add(new(SizeType.Percent, 100));

            if (keys.Length == 0)
            {
                Label empty = new()
                {
                    Text = strings["NoParameters"], AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Left
                };

                fields.Controls.Add(empty, 0, 1);
                fields.SetColumnSpan(empty, 2);
            }
        }
        finally
        {
            fields.ResumeLayout();
            rebuildingFields = false;
        }

        UpdateLabelWidths();
    }

    private void UpdateLabelWidths()
    {
        if (rebuildingFields || updatingLabelWidths || IsDisposed || Disposing)
        {
            return;
        }

        updatingLabelWidths = true;
        fields.SuspendLayout();

        try
        {
            foreach (Label label in fields.Controls.OfType<Label>().ToArray())
            {
                double fraction = fields.GetColumnSpan(label) == 2 ? 1 : fields.GetColumn(label) == 0 ? 0.35 : 0.65;
                int width = (int)(fields.ClientSize.Width * fraction);
                Size maximumSize = new(Math.Max(1, width - label.Margin.Horizontal), 0);

                if (label.MaximumSize != maximumSize)
                {
                    label.MaximumSize = maximumSize;
                }
            }
        }
        finally
        {
            fields.ResumeLayout();
            updatingLabelWidths = false;
        }
    }
}