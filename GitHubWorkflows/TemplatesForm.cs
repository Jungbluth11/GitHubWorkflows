using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GitHubWorkflows;

internal sealed class TemplatesForm : Form
{
    private readonly Button generateParametersButton;
    private readonly Label yamlHelp;
    private readonly List<WorkflowTemplate> templates;
    private readonly ListBox templateList = new() {Dock = DockStyle.Fill};
    private readonly ParameterDefaultsEditor defaultsEditor;

    private readonly TextBox contentBox = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ScrollBars = ScrollBars.Both,
        AcceptsReturn = true,
        AcceptsTab = true,
        WordWrap = false,
        Font = new("Consolas", 10)
    };

    private readonly TextBox fileBox = new() {Dock = DockStyle.Fill};
    private readonly TextBox nameBox = new() {Dock = DockStyle.Fill};
    private readonly UiStrings strings;

    private bool updatingList;
    private int selectedIndex = -1;

    internal TemplatesForm(List<WorkflowTemplate> templates, UiStrings strings)
    {
        this.templates = templates;
        this.strings = strings;
        Text = strings["TemplatesTitle"];
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Size = new(950, 720);
        MinimumSize = new(700, 500);
        AutoScaleMode = AutoScaleMode.Dpi;

        SplitContainer split = new() {Dock = DockStyle.Fill, Width = 850, SplitterDistance = 230, FixedPanel = FixedPanel.Panel1};

        FlowLayoutPanel listButtons = new() {Dock = DockStyle.Bottom, AutoSize = true};
        Button add = new() {Text = strings["Add"], AutoSize = true};
        Button remove = new() {Text = strings["Remove"], AutoSize = true};
        Button import = new() {Text = strings["Import"], AutoSize = true};
        listButtons.Controls.AddRange(new Control[] {add, remove, import});
        split.Panel1.Controls.Add(templateList);
        split.Panel1.Controls.Add(listButtons);

        TableLayoutPanel editor = new() {Dock = DockStyle.Fill, ColumnCount = 1, Padding = new(12)};
        editor.RowStyles.Add(new(SizeType.AutoSize));
        editor.RowStyles.Add(new(SizeType.AutoSize));
        editor.RowStyles.Add(new(SizeType.AutoSize));
        editor.RowStyles.Add(new(SizeType.AutoSize));
        editor.RowStyles.Add(new(SizeType.AutoSize));
        editor.RowStyles.Add(new(SizeType.Percent, 50));
        editor.RowStyles.Add(new(SizeType.AutoSize));
        editor.RowStyles.Add(new(SizeType.Percent, 50));
        editor.Controls.Add(new Label {Text = strings["TemplateName"], AutoSize = true});
        editor.Controls.Add(nameBox);
        editor.Controls.Add(new Label {Text = strings["WorkflowFileName"], AutoSize = true});
        editor.Controls.Add(fileBox);

        yamlHelp = new() {Text = strings["YamlHelp"], AutoSize = true};

        editor.Controls.Add(yamlHelp);
        editor.SizeChanged += OnEditorSizeChanged;
        editor.Controls.Add(contentBox);
        generateParametersButton = new() {Text = strings["GenerateParameters"], AutoSize = true, Anchor = AnchorStyles.Left};
        editor.Controls.Add(generateParametersButton);
        defaultsEditor = new(strings);
        editor.Controls.Add(defaultsEditor);
        split.Panel2.Controls.Add(editor);

        FlowLayoutPanel footer = new()
        {
            Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new(8)
        };

        Button save = new() {Text = strings["Save"], AutoSize = true, TabIndex = 0};
        Button cancel = new() {Text = strings["Cancel"], AutoSize = true, DialogResult = DialogResult.Cancel, TabIndex = 1};
        footer.Controls.AddRange(new Control[] {cancel, save});
        Controls.Add(split);
        Controls.Add(footer);
        CancelButton = cancel;

        templateList.SelectedIndexChanged += OnTemplateListSelectedIndexChanged;
        generateParametersButton.Click += OnGenerateParametersButtonClick;
        add.Click += OnAddClick;
        import.Click += OnImportClick;

        remove.Click += OnRemoveClick;

        save.Click += OnSaveClick;

        RefreshList(templates.Count > 0 ? 0 : -1);
    }

    private void OnAddClick(object sender, EventArgs e)
    {
        AddTemplate("", "", "");
    }

    private void OnEditorSizeChanged(object sender, EventArgs e)
    {
        Control container = (Control)sender;

        yamlHelp.MaximumSize = new(
            Math.Max(1, container.ClientSize.Width - container.Padding.Horizontal - yamlHelp.Margin.Horizontal), 0);
    }

    private void OnGenerateParametersButtonClick(object sender, EventArgs e)
    {
        try
        {
            defaultsEditor.UpdateParameters(contentBox.Text);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, strings.ErrorMessage(exception), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnImportClick(object sender, EventArgs e)
    {
        using OpenFileDialog dialog = new() {Filter = strings["YamlFiles"] + " (*.yml;*.yaml)|*.yml;*.yaml"};

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            try
            {
                AddTemplate(Path.GetFileNameWithoutExtension(dialog.FileName),
                    Path.GetFileName(dialog.FileName), File.ReadAllText(dialog.FileName));
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, strings.ErrorMessage(exception), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void OnRemoveClick(object sender, EventArgs e)
    {
        if (selectedIndex >= 0)
        {
            int index = selectedIndex;
            templates.RemoveAt(index);
            RefreshList(Math.Min(index, templates.Count - 1));
        }
    }

    private void OnSaveClick(object sender, EventArgs e)
    {
        try
        {
            SaveEditor();
            TemplateStore.Save(templates);
            DialogResult = DialogResult.OK;
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, strings.ErrorMessage(exception), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnTemplateListSelectedIndexChanged(object sender, EventArgs e)
    {
        SelectTemplate();
    }

    private void AddTemplate(string name, string file, string content)
    {
        SaveEditor();
        templates.Add(new() {Name = name, FileName = file, Content = content});
        RefreshList(templates.Count - 1);
    }

    private string GetDisplayName(WorkflowTemplate template)
    {
        return string.IsNullOrWhiteSpace(template.Name) ? strings["NewWorkflow"] : template.Name;
    }

    private void RefreshList(int index)
    {
        updatingList = true;
        templateList.Items.Clear();
        templateList.Items.AddRange(templates.Select(GetDisplayName).Cast<object>().ToArray());
        templateList.SelectedIndex = index;
        updatingList = false;
        selectedIndex = -1;
        SelectTemplate();
    }

    private void SaveEditor()
    {
        if (selectedIndex < 0)
        {
            return;
        }

        WorkflowTemplate template = templates[selectedIndex];
        template.Name = nameBox.Text.Trim();
        template.FileName = fileBox.Text.Trim();
        template.Content = contentBox.Text.Replace("\r\n", "\n").Replace('\r', '\n');
        string[] parameters = TemplateStore.GetParameters(template.Content);
        template.ParameterDefaults = new();

        foreach (WorkflowParameterDefault value in defaultsEditor.Values)
        {
            if (parameters.Contains(value.Name))
            {
                template.ParameterDefaults.Add(value);
            }
        }

        updatingList = true;
        templateList.Items[selectedIndex] = GetDisplayName(template);
        updatingList = false;
    }

    private void SelectTemplate()
    {
        if (updatingList)
        {
            return;
        }

        int nextIndex = templateList.SelectedIndex;
        SaveEditor();
        updatingList = true;
        templateList.SelectedIndex = nextIndex;
        updatingList = false;
        selectedIndex = nextIndex;
        bool enabled = selectedIndex >= 0;
        nameBox.Enabled = fileBox.Enabled = contentBox.Enabled = enabled;
        generateParametersButton.Enabled = enabled;
        WorkflowTemplate template = enabled ? templates[selectedIndex] : new();
        nameBox.Text = template.Name ?? "";
        fileBox.Text = template.FileName ?? "";
        defaultsEditor.LoadTemplate(enabled ? template : null);
        contentBox.Text = (template.Content ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
    }
}