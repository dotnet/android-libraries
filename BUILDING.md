# Building

## Prerequisites

Before building the libraries and samples in this repository, you will need to install:

  * The pinned nightly .NET 12 SDK and Android workload:

    ```powershell
    pwsh ./eng/provision-dotnet.ps1
    ```

    This installs into `.dotnet` without changing the machine-wide SDK. Use
    `.dotnet/dotnet` (`.dotnet\dotnet.exe` on Windows) for the commands below.

  * [Cake .NET Tool](http://cakebuild.net):

    ```dotnetcli
    dotnet tool install -g cake.tool
    ```

  * [Microsoft OpenJDK *21*](https://learn.microsoft.com/en-us/java/openjdk/download#openjdk-21)

    The `javac` from your JDK 21 installation must be *first* in `$PATH`/`%PATH%`.

  * The [Android SDK](https://developer.android.com/studio), and the
    `ANDROID_SDK_ROOT` environment variable set to the Android SDK location.

    API 37.2 and build-tools 37.0.0 must be installed. The minimum supported
    deployment target is API 24.

    If you have a [dotnet/android](https://github.com/dotnet/android/) build,
    then these should work:

    ```sh
    # macOS
    export ANDROID_SDK_ROOT=$HOME/android-toolchain/sdk
    ```

    ```cmd
    rem Windows
    set ANDROID_SDK_ROOT=%HOMEDRIVE%%HOMEPATH%/android-toolchain/sdk
    ```

  * For API diffs install `api-tools`

    ```dotnetcli
    dotnet tool install -g api-tools
    ```

## Compiling

You can now build all the packages by running:

```sh
dotnet cake
```

If you are going to make changes to the `config.json`, then you can run the `packages` target to re-generate all the necessary files:

```sh
dotnet cake --target=packages
```

### Advanced scenarios

Simple build (`ci` build done on CI Azure DevOps servers):

```
dotnet cake -t=ci
```

Clean `ci` build followed by nuget API diff and then several utility tqrgets:

On MacOSX (and Linux):

```bash
dotnet cake -t=clean && dotnet cake -t=ci && dotnet cake nuget-diff.cake && dotnet cake utilities.cake
```

#### Build (`build.cake`)

*   `inject-variables`

*   `check-tools`

*   `tools-update`

*   `javadocs`

        Prepares javadocs for parameter names.

*   `binderate`

    Runs `binderator` on `config.json` data.

*   `binderate-config-verify`

    Verifies versions in `config.json`

*   `binderate-diff`

    Runs `diff` to see details of the update.

*   `binderate-fix`

*   `binderate-nuget-check`

*   `metadata-verify`

*   `libs`

    Builds projects (assemblies - libraries - libs)

*   `libs-native`

    Builds native maven projects with gradle.

*   `nuget`

    Generates (packaging) NuGet packages for projects.
    
*   `all-packages-tests`

    Runs 'AllPackagesTests' test suite without first building packages.
    
*   `build-run-all-packages-tests`

    Builds NuGet packages first and then runs 'AllPackagesTests' test suite.

*   `api-diff`

*   `diff`

*   `clean`

    Cleans folders and files.

*   `packages`

*   `full-run`

*   `ci`

    Builds projects on CI (`libs`, `nuget`, `samples`).
    
*   `update-config`

    Updates config.json to the latest versions found in Maven.
    
*   `bump-config`

    Increments the NuGet patch version of all packages in config.json.
    
*   `sort-config`

    Sorts config.json file using the canonical sort.
    
*   `published-config`

    Shows which NuGet package versions in config.json have been published to NuGet.org.

#### Nuget API diff (`nuget-diff.cake`)

Reports are grouped by NuGet package ID and version so that different versions of the same package have separate reports. Servicing packages use a separate output directory and are marked `[SERVICING]` in the CI summary.

#### Utilities (`utilities.cake`)

*   `generate-component-governance`

    Generates Components Governance `cgmanifest.json`

*   `mappings-artifact-nuget`

    Generates mapping maven artifacts to nuget packages.

*   `list-artifacts`

    Generate list of the maven artifacts and its nuget package.

*   `spell-check`

    Spell checks namespaces and nuget packages.

*   `namespace-check`

    Verifies namespaces (names and casing)

*   `binderate-diff`

    Runs `diff` to see details of the update.

*   `target-sdk-version-check`

    Verification of TFMs.

*   `api-diff-markdown-info-pr`

    Generates Markdown about update info for PRs (weekly stable updates)

*   `api-diff-analysis`

    Generates Markdown about update info for PRs (weekly stable updates)

*   `nuget-structure-analysis`

    Unpacks nuget packages, so the structure can be verified.

*   `read-analysis-files`

    Opens analysis files (API diff, spell checking, etc) VS Code required.

*   `generate-markdown-publish-log`

    Generates MarkDown based on CI NuGet publish log.

*   `dependencies`

    WIP: dependency trees generation (Maven and Nuget)

*   `generate-namespace-file`

    Writes `published-namespaces.txt` from the binding assemblies in
    `generated/**/obj/`. A namespace is included only if it contains at least
    one public top-level type. Run this only after a successful full build;
    partial build outputs drop the namespaces of projects that were not built.

*   `verify-namespace-file`

    Compares the namespaces of the current build outputs (same rules as
    `generate-namespace-file`) with `published-namespaces.txt`.

*   `Default`

    Default target - `ci`
