using System.Collections.Generic;

namespace GitHubWorkflows;

public sealed class WorkflowTemplate
{
    public string Content { get; set; }
    public string FileName { get; set; }
    public string Name { get; set; }
    public List<WorkflowParameterDefault> ParameterDefaults { get; set; } = new();
}