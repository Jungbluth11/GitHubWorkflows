# GitHub Workflows

GitHub Workflows is a Visual Studio 2026 extension for creating GitHub Actions workflows from reusable YAML templates and opening GitHub repositories directly from Solution Explorer.

Define your workflow templates once, configure project-specific parameters, and reuse them across your solutions and repositories.

## Features

- Create GitHub Actions workflow files directly from a solution or project context menu.
- Create, edit, import, and remove reusable YAML templates.
- Automatically generate input fields for template parameters.
- Prepopulate parameters with fixed values or information about the selected project, solution, and Git repository.
- Preserve existing GitHub Actions expressions such as `${{ github.ref }}`.
- Open the repository's GitHub page in your default browser.
- Use a localized interface that follows the Visual Studio language setting.

## Requirements

- Windows with Visual Studio 2026 (version 18.12 or later, x64).
- Git installed and available on `PATH`.
- A saved solution or project.
- A GitHub `origin` remote to use the **Open GitHub Repository** command.


## Getting started

### Create a template

1. Open **Tools > GitHub Workflow Templates...** in Visual Studio.
2. Select **Add** to create a template or **Import YAML...** to use an existing `.yml` or `.yaml` file.
3. Enter a unique template name, a workflow file name (such as `build.yml`), and the YAML content.
4. If the template contains parameters, select **Generate parameters** and optionally configure their default values.
5. Select **Save**.

Templates are stored per Windows user in `%LOCALAPPDATA%\GitHubWorkflows\templates.xml` and can be reused across repositories.

### Create a workflow

1. Open a solution.
2. Right-click the solution or a project in Solution Explorer.
3. Select **Add GitHub Workflow...**.
4. Choose a template and enter or review the parameter values.
5. Select **Create**.

The extension creates the workflow in `.github/workflows/` at the Git repository root. If no repository has been initialized, it uses the solution directory or the project directory when no solution directory is available. The file is added to the solution under the `.github` and `workflows` solution folders and opened in Visual Studio. Existing workflow files are protected from accidental overwrites.

Review, commit, and push the generated workflow to make it available on GitHub.

### Open the GitHub repository

Right-click a solution or project and select **Open GitHub Repository**. The extension resolves the `origin` remote, including standard HTTPS and SSH GitHub URLs, and opens the corresponding repository page in your default browser.

## Template parameters

Use the syntax `{{parameter_name}}` to define a dynamic YAML value. Each unique parameter becomes an input field when creating a workflow. Parameter names are case-sensitive and may contain letters, digits, and underscores. Start each name with a letter or underscore.

The extension inserts parameter values verbatim. Include quotes in the template when required by YAML, for example `name: "{{workflow_name}}"`. Use an unquoted placeholder such as `timeout-minutes: {{timeout}}` for numeric values.

### Example

Create a template named `Manual workflow` with the file name `manual.yml` and the following content.

```yaml
name: {{workflow_name}}

on:
  workflow_dispatch:

jobs:
  report:
    runs-on: ubuntu-latest
    steps:
      - name: Show project and Git reference
        env:
          PROJECT_PATH: {{project_path}}
          GIT_REF: ${{ github.ref }}
        run: |
          echo "$PROJECT_PATH"
          echo "$GIT_REF"
```

Click **Generate parameters** and configure these defaults.

| Parameter | Default value |
| --- | --- |
| `workflow_name` | `${projectName} workflow` |
| `project_path` | `${projectPath}` |

When you create the workflow from a project context menu, the extension fills in the corresponding values. You can edit them before creating the file. The GitHub Actions expression `${{ github.ref }}` is preserved for evaluation when the workflow runs.

### Available default variables

Use `${variableName}` in a parameter's default value. You can also combine variables with fixed text, such as `${projectDirectory}/README.md`.

| Variable | Description |
| --- | --- |
| `${projectName}` | Selected project name without the file extension. |
| `${projectPath}` | Selected project file path relative to the workflow root. |
| `${projectDirectory}` | Selected project directory relative to the workflow root. |
| `${solutionName}` | Solution file name without the file extension. |
| `${solutionPath}` | Solution file path relative to the workflow root. |
| `${solutionDirectory}` | Solution directory relative to the workflow root. |
| `${repositoryName}` | Local Git repository root directory name, or the workflow root directory name before repository initialization. |

Relative paths are based on the workflow root, use forward slashes (`/`), and represent the root itself with `.`. If a default depends on an unavailable variable, its input field is left empty so you can enter a value manually.

## Development

The extension is written in C# using .NET Framework 4.8, the Visual Studio SDK, and Windows Forms. Tests use NUnit.

### Build from source

1. Install Visual Studio 2026 with the **Visual Studio extension development** workload and the .NET Framework 4.8 targeting pack.
2. Open `GitHubWorkflows.sln`.
3. Restore NuGet packages and build the solution in the `Release` configuration.

Alternatively, run the following command from a Visual Studio Developer PowerShell in the repository root.

```powershell
msbuild GitHubWorkflows.sln /restore /p:Configuration=Release
```

The generated extension package is located at `GitHubWorkflows/bin/Release/GitHubWorkflows.vsix`.

### Run tests

Use Visual Studio's **Test Explorer** to discover and run the NUnit tests in `GitHubWorkflows.Tests`. The tests cover template validation, workflow generation, parameter defaults, context variables, and template editor behavior.