using System;
using System.Globalization;
using System.Resources;

namespace GitHubWorkflows;

internal sealed class UiStrings
{
    private static readonly ResourceManager Resources = new("GitHubWorkflows.Resources.Strings", typeof(UiStrings).Assembly);

    private readonly CultureInfo culture;

    internal string this[string name] => Resources.GetString(name, culture) ??
                                         throw new InvalidOperationException("Missing UI resource: " + name);

    internal UiStrings(int localeId)
    {
        try
        {
            culture = CultureInfo.GetCultureInfo(localeId);
        }
        catch (CultureNotFoundException)
        {
            culture = CultureInfo.GetCultureInfo("en-US");
        }
    }

    internal string ErrorMessage(Exception exception)
    {
        return exception is WorkflowException workflowException
            ? string.Format(culture, this[workflowException.ResourceName], workflowException.Arguments)
            : this["GenericError"] + Environment.NewLine + Environment.NewLine + exception.Message;
    }
}