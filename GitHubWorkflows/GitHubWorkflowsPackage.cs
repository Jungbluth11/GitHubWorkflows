using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Imaging;
using Microsoft.VisualStudio.Imaging.Interop;
using Microsoft.VisualStudio.PlatformUI;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Process = System.Diagnostics.Process;
using Task = System.Threading.Tasks.Task;

namespace GitHubWorkflows;

[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[ProvideMenuResource("Menus.ctmenu", 20)]
[ProvideAutoLoad(UIContextGuids80.NoSolution, PackageAutoLoadFlags.BackgroundLoad)]
[ProvideAutoLoad(UIContextGuids80.SolutionExists, PackageAutoLoadFlags.BackgroundLoad)]
[Guid("7C7A09B5-ABD5-4600-933D-525C0215B71F")]
public sealed class GitHubWorkflowsPackage : AsyncPackage
{
    private static readonly Guid CommandSet = new("C4F1CFD8-D2CE-4F47-B135-2C479AEAB513");

    private DTE dte;
    private IImageHandle darkIcon;
    private IImageHandle lightIcon;

    protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
    {
        await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        dte = (DTE)await GetServiceAsync(typeof(DTE));
        OleMenuCommandService service = (OleMenuCommandService)await GetServiceAsync(typeof(IMenuCommandService));
        UiStrings strings = new(dte.LocaleID);

        await GetServiceAsync(typeof(SVsImageService));
        await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        AddCommand(service, 0x0100, AddWorkflow, strings["AddWorkflowTitle"] + "...");
        AddCommand(service, 0x0101, OpenRepository, strings["OpenRepository"]);
        AddCommand(service, 0x0102, ShowSettings, strings["TemplatesTitle"] + "...");

        IVsUIShell shell = (IVsUIShell)await GetServiceAsync(typeof(SVsUIShell));
        await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,
            new Action(() =>
            {
                ThreadHelper.ThrowIfNotOnUIThread();
                shell.UpdateCommandUI(1);
            }));
    }

    private static bool IsSolutionFolder(Project project, string name)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        return project != null
               && string.Equals(project.Kind, ProjectKinds.vsProjectKindSolutionFolder, StringComparison.OrdinalIgnoreCase)
               && string.Equals(project.Name, name, StringComparison.OrdinalIgnoreCase);
    }

    private static IImageHandle LoadMenuIcon(string fileName)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        ImageLibrary library = ImageLibrary.Default;

        if (library == null)
        {
            return null;
        }

        using Stream stream =
            typeof(GitHubWorkflowsPackage).Assembly.GetManifestResourceStream("GitHubWorkflows.Resources." + fileName);

        BitmapFrame image = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);

        return library.AddCustomImage(image, false);
    }

    private void AddCommand(OleMenuCommandService service, int id, Action action, string text)
    {
        OleMenuCommand command = new((_, _) => Execute(action), new(CommandSet, id)) {Text = text};

        command.BeforeQueryStatus += (_, _) =>
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            SetMenuIcon(command);
            command.Visible = true;
        };

        service.AddCommand(command);
        SetMenuIcon(command);
    }

    private void AddWorkflow()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        UiStrings strings = new(dte.LocaleID);
        string solutionPath = dte.Solution.FullName;
        string solutionDirectory = File.Exists(solutionPath) ? Path.GetDirectoryName(solutionPath) : null;
        string root = GitRepository.FindWorkflowRoot(GetDirectory(), solutionDirectory);
        List<WorkflowTemplate> templates = TemplateStore.Load();

        if (templates.Count == 0)
        {
            ShowSettings();
            templates = TemplateStore.Load();

            if (templates.Count == 0)
            {
                return;
            }
        }

        Dictionary<string, string> context = WorkflowContext.Create(root, GetSelectedProjectPath(),
            File.Exists(solutionPath) ? solutionPath : null);

        using CreateWorkflowForm dialog = new(templates, strings, context);

        if (ShowModalDialog(dialog) != DialogResult.OK)
        {
            return;
        }

        string path = TemplateStore.Write(root, dialog.Template, dialog.Values);
        AddWorkflowToSolution(path);
        VsShellUtilities.OpenDocument(this, path);
    }

    private void AddWorkflowToSolution(string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        Solution2 solution = (Solution2)dte.Solution;

        if (!solution.IsOpen)
        {
            return;
        }

        path = Path.GetFullPath(path);
        Project githubFolder = null;

        foreach (Project project in solution.Projects)
        {
            if (IsSolutionFolder(project, ".github"))
            {
                githubFolder = project;

                break;
            }
        }

        githubFolder ??= solution.AddSolutionFolder(".github");
        Project workflowsFolder = null;

        foreach (ProjectItem item in githubFolder.ProjectItems)
        {
            if (IsSolutionFolder(item.SubProject, "workflows"))
            {
                workflowsFolder = item.SubProject;

                break;
            }
        }

        workflowsFolder ??= ((SolutionFolder)githubFolder.Object).AddSolutionFolder("workflows");

        foreach (ProjectItem item in workflowsFolder.ProjectItems)
        {
            if (item.FileCount > 0 &&
                string.Equals(Path.GetFullPath(item.FileNames[1]), path, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        workflowsFolder.ProjectItems.AddFromFile(path);

        if (File.Exists(solution.FullName))
        {
            solution.SaveAs(solution.FullName);
        }
    }

    private void Execute(Action action)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        try
        {
            action();
        }
        catch (Exception exception)
        {
            UiStrings strings = new(dte.LocaleID);

            VsShellUtilities.ShowMessageBox(this, strings.ErrorMessage(exception), strings["ExtensionTitle"],
                OLEMSGICON.OLEMSGICON_CRITICAL, OLEMSGBUTTON.OLEMSGBUTTON_OK, OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_FIRST);
        }
    }

    private string GetDirectory()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        string project = GetSelectedProjectPath();

        if (!string.IsNullOrEmpty(project))
        {
            return Path.GetDirectoryName(project);
        }

        string solution = dte.Solution.FullName;

        if (string.IsNullOrWhiteSpace(solution))
        {
            throw new WorkflowException("OpenSolution", "Open a saved solution first.");
        }

        return Directory.Exists(solution) ? solution : Path.GetDirectoryName(solution);
    }

    private string GetSelectedProjectPath()
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (dte.SelectedItems.Count == 1)
        {
            Project project = dte.SelectedItems.Item(1).Project;

            if (project != null && File.Exists(project.FullName))
            {
                return project.FullName;
            }
        }

        return null;
    }

    private void OpenRepository()
    {
        string directory = GetDirectory();
        Uri uri = GitRepository.GetGitHubUri(directory);
        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) {UseShellExecute = true});
    }

    private void SetMenuIcon(OleMenuCommand command)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        Color background = VSColorTheme.GetThemedColor(
            EnvironmentColors.CommandBarMenuBackgroundGradientBeginColorKey);

        IImageHandle icon = background.GetBrightness() < 0.5f
            ? darkIcon ??= LoadMenuIcon("menu-icon.theme-dark.png")
            : lightIcon ??= LoadMenuIcon("menu-icon.theme-light.png");

        if (icon != null)
        {
            command.ImageMoniker = icon.Moniker;
        }
    }

    private DialogResult ShowModalDialog(Form dialog)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        IVsUIShell shell = (IVsUIShell)GetService(typeof(SVsUIShell));
        ErrorHandler.ThrowOnFailure(shell.GetDialogOwnerHwnd(out IntPtr handle));
        ErrorHandler.ThrowOnFailure(shell.EnableModeless(0));

        try
        {
            return dialog.ShowDialog(new DialogOwner(handle));
        }
        finally
        {
            ErrorHandler.ThrowOnFailure(shell.EnableModeless(1));
        }
    }

    private void ShowSettings()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        UiStrings strings = new(dte.LocaleID);
        using TemplatesForm dialog = new(TemplateStore.Load(), strings);
        ShowModalDialog(dialog);
    }

    private sealed class DialogOwner : IWin32Window
    {
        internal DialogOwner(IntPtr handle)
        {
            Handle = handle;
        }

        public IntPtr Handle { get; }
    }
}