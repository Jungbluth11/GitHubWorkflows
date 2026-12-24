using System;

namespace GitHubWorkflows;

internal sealed class WorkflowException : InvalidOperationException
{
    internal object[] Arguments { get; }
    internal string ResourceName { get; }

    internal WorkflowException(string resourceName, string message, params object[] arguments)
        : base(message)
    {
        ResourceName = resourceName;
        Arguments = arguments;
    }
}
