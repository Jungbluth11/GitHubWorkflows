using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

namespace GitHubWorkflows;

public sealed class WorkflowTemplate
{
    public string Content { get; set; }
    public string FileName { get; set; }
    public string Name { get; set; }
    public List<WorkflowParameterDefault> ParameterDefaults { get; set; } = new();
}

public sealed class WorkflowParameterDefault
{
    public string Name { get; set; }
    public string Value { get; set; }
}

internal static class TemplateStore
{
    internal const string ParameterPattern = @"(?<!\$)\{\{([a-zA-Z_][a-zA-Z0-9_]*)\}\}";
    private const string VariablePattern = @"\$\{([a-zA-Z_][a-zA-Z0-9_]*)\}";

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GitHubWorkflows", "templates.xml");

    private static readonly XmlSerializer Serializer = new(typeof(List<WorkflowTemplate>));

    internal static string[] GetParameters(string content) => Regex.Matches(content ?? "", ParameterPattern)
        .Cast<Match>().Select(match => match.Groups[1].Value).Distinct().ToArray();

    internal static List<WorkflowTemplate> Load()
    {
        if (!File.Exists(SettingsPath))
        {
            return new();
        }

        using FileStream stream = File.OpenRead(SettingsPath);

        return (List<WorkflowTemplate>) Serializer.Deserialize(stream);
    }

    internal static string ResolveDefault(WorkflowTemplate template, string parameter, IReadOnlyDictionary<string, string> context)
    {
        string expression = template.ParameterDefaults?.FirstOrDefault(value => value.Name == parameter)?.Value ?? "";
        bool unresolved = false;
        string result = Regex.Replace(expression, VariablePattern, match =>
        {
            if (context.TryGetValue(match.Groups[1].Value, out string value) && !string.IsNullOrEmpty(value))
            {
                return value;
            }

            unresolved = true;

            return "";
        });

        return unresolved ? "" : result;
    }

    internal static void Save(List<WorkflowTemplate> templates)
    {
        foreach (WorkflowTemplate template in templates)
        {
            Validate(template);
        }

        if (templates.Select(template => template.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != templates.Count)
        {
            throw new WorkflowException("UniqueTemplateNames", "Template names must be unique.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
        string temporaryPath = SettingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";

        try
        {
            using (FileStream stream = File.Create(temporaryPath))
            {
                Serializer.Serialize(stream, templates);
            }

            if (File.Exists(SettingsPath))
            {
                File.Replace(temporaryPath, SettingsPath, null);
            }
            else
            {
                File.Move(temporaryPath, SettingsPath);
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    internal static void Validate(WorkflowTemplate template)
    {
        if (string.IsNullOrWhiteSpace(template.Name) || string.IsNullOrWhiteSpace(template.Content))
        {
            throw new WorkflowException("TemplateRequired", "Every template requires a name and YAML content.");
        }

        if (string.IsNullOrWhiteSpace(template.FileName) ||
            !Regex.IsMatch(template.FileName, @"^[A-Za-z0-9][A-Za-z0-9_.-]*\.ya?ml$", RegexOptions.IgnoreCase))
        {
            throw new WorkflowException("InvalidWorkflowFileName", "The workflow file name must be a simple .yml or .yaml file name.");
        }
    }

    internal static string Write(string root, WorkflowTemplate template, Dictionary<string, string> values)
    {
        Validate(template);
        string yaml = Regex.Replace(template.Content, ParameterPattern, match =>
        {
            string key = match.Groups[1].Value;

            return values.TryGetValue(key, out string value)
                ? value
                : match.Value;
        });
        if (Regex.IsMatch(yaml, ParameterPattern))
        {
            throw new WorkflowException("UnresolvedParameter", "The template contains an unresolved parameter.");
        }

        string directory = Path.Combine(root, ".github", "workflows");
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, template.FileName);

        if (File.Exists(path))
        {
            throw new WorkflowException("WorkflowAlreadyExists", "The workflow already exists: " + path, path);
        }

        string temporaryPath = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");

        try
        {
            File.WriteAllText(temporaryPath, yaml.Replace("\r\n", "\n").Replace('\r', '\n'), new UTF8Encoding(false));
            File.Move(temporaryPath, path);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }

        return path;
    }
}

