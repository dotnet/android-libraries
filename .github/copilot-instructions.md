# Copilot Instructions for .NET Android Libraries Repository

**Note**: Update this file with new learnings to keep suggestions accurate.

## Repository Overview

Creates .NET for Android bindings for Google's Java/Kotlin libraries (AndroidX, Play Services, Firebase, ML Kit, etc.) using a **config-driven approach** with `config.json` and the "binderator" tool.

## Key Files & Directories
- **`config.json`**: Master config for 600+ Maven artifacts → NuGet packages. Update via `dotnet cake --target=update-config` or `bump-config`, not manually.
- **`build.cake`**: Main Cake build script
- **`source/{groupId}/{artifactId}/`**: Binding customizations (Additions/, Transforms/, Metadata.xml)
- **`generated/`**: Auto-generated projects (not in source control)
- **`source/AssemblyInfo.cs`**: **DO NOT EDIT** - contains placeholder tokens

## Target Frameworks
- `net12.0-android37.2` (minimum Android API 24)
- Legacy Xamarin.Android support ended May 1, 2024

Run `pwsh ./eng/provision-dotnet.ps1` to install the pinned nightly toolchain.
See `docs/development-tips.md` for preview versioning and dependency updates.

## Common Build Commands
```bash
dotnet cake                        # Full build
dotnet cake -t=ci                  # CI build
dotnet cake --target=libs          # Build libraries only
dotnet cake --target=binderate     # Regenerate projects from config
dotnet cake --target=update-config # Update to latest Maven versions
dotnet cake --target=bump-config   # Increment NuGet revision (4th component)
```

### Copilot Agent Environment
`.github/workflows/copilot-setup-steps.yml` runs only `dotnet cake --target=binderate`.
The `generated/` projects exist, but nothing is built. To build all libraries, run
`dotnet cake --target=libs` (about 30 minutes). Do not add a full build to the setup
steps: Copilot code review uses the same file and stops after 20 or 45 minutes.

## config.json Entry Structure
```json
{
  "groupId": "androidx.activity",
  "artifactId": "activity", 
  "version": "1.10.1",           // Maven version
  "nugetVersion": "1.10.1.2",    // 4th component for NuGet-only changes
  "nugetId": "Xamarin.AndroidX.Activity",
  "dependencyOnly": false        // true = transitive dep, no standalone package
}
```

## Binding Customizations (in `source/{groupId}/{artifactId}/`)
- **`Additions/*.cs`**: Extra C# code added to bindings
- **`Metadata.xml`**: Fix parameter names, remove problematic APIs
- **`Transforms/`**: XML transforms for generated API
- **`merge.targets`**: Custom MSBuild targets

### Common Metadata Patterns
```xml
<!-- Remove problematic API -->
<remove-node path="/api/package[@name='com.example']/class[@name='Problematic']" />

<!-- Fix parameter name -->
<attr path="//method[@name='example']/parameter[@name='p0']" name="name">properName</attr>

<!-- Change managed namespace -->
<attr path="/api/package[@name='androidx.example']" name="managedName">AndroidX.Example</attr>
```

Reference: https://github.com/dotnet/java-interop/wiki/Troubleshooting-Android-Bindings-Issues

### Internal Java Packages

Do not bind newly encountered implementation packages with an `internal`
segment in the Java package name. Confirm upstream intent from the package or
type declarations (for example, `@RestrictTo`). Exclude the package and its
subpackages in the artifact's `Transforms/Metadata.xml`, not in a global
transform. For example:

```xml
<remove-node path="/api/package[@name='androidx.example.internal' or starts-with(@name, 'androidx.example.internal.')]" />
```

Check whether supported API signatures, base types, or interfaces depend on
the filtered types. Do not remove previously shipped APIs or break supported
signatures just to eliminate an `Internal` namespace; flag those cases for
compatibility review. Rebuild and review the generated `PublicAPI.Unshipped.txt`
and namespace changes. Do not delete entries from `published-namespaces.txt`
while the build still emits those namespaces.

## Common Issues and Fixes

### Maven Feed Availability for Update PRs

Local and Copilot agent builds download Maven artifacts from the public Google and
Maven Central repositories. Only Azure DevOps CI (`RUNNINGONCI=true`) uses the
`dotnet-public-maven` mirror feed.

Do **not** run `build/gradle/mirror-dependencies.ps1` or use the `maven-mirroring`
skill unless a maintainer asks for it. They need Azure credentials, which the
Copilot agent does not have. Do not set `RUNNINGONCI=true` locally, and do not
request `dotnet-public-maven` URLs directly.

If an existing Azure DevOps CI build fails with
`401 (Unauthorized - No local versions of package ...)` from
`dotnet-public-maven`, do **not** hold, freeze, or revert the version. Report the
missing artifacts in the PR description; a maintainer will seed the feed.
Hold a version only for real binding or dependency problems.

### CS0535: Interface Implementation Mismatch
When Java method overloading doesn't map to C# interface requirements:
```csharp
// Add in source/{groupId}/{artifactId}/Additions/ClassName.cs
namespace PackageName;
public partial class ClassName
{
    public unsafe void Method(IEncoder encoder, Java.Lang.Object? value)
        => this.Method(encoder, (SpecificType?) value);
}
```

### Missing `IRecord`/Interface Chain (Kotlin `@PublishedApi internal`)
When concrete classes lose an `implements` to a public interface because an
intermediate Kotlin interface is `@PublishedApi internal` (or otherwise has
`visibility=""` from class-parse), the binding generator drops the intermediate
type and strips it from every implementer.

**Do NOT** force `<attr ... name="visibility">public</attr>` on the dropped
interface — `metadata-verify` (build/cake/validations.cake) will fail with
"Preventing exposing/surfacing interfaces with default package accessibility
as public", and it correctly protects against republishing types upstream
explicitly marked internal.

**Instead**, inject the public ancestor directly onto each concrete implementer
using `<add-node>` with an XPath that matches by the dropped intermediate(s):
```xml
<add-node path="/api/package[@name='pkg']/class[implements[@name='pkg.InternalIntermediate']]">
  <implements name="pkg.PublicAncestor" name-generic-aware="pkg.PublicAncestor"></implements>
</add-node>
```
This preserves the public chain without exposing the internal intermediary.
See `source/GPS.Metadata.Common.xml` (ReflectedParcelable/Parcelable) and
`source/androidx.health.connect/connect-client/Transforms/Metadata.xml`
(IntervalRecord/InstantaneousRecord/SeriesRecord → Record) for examples.

### Servicing Old Exact-Pinned Dependencies (NU1703)
Some old artifacts pin an exact old Maven version (for example `play-services-gass`
20.0.0 pins `play-services-ads-lite [20.0.0]`). If the published NuGet package for
that version supports only MonoAndroid, NuGet shows NU1703. Do not remap the pin
to a newer version. Rebind the old version as a new NuGet revision in
`servicing/config.json` (customizations in `servicing/source/`, build with
`dotnet cake --target=nuget-servicing`). See "Servicing Packages" in
`docs/development-tips.md`.

### Build File Locking Errors (XARLP7024)
Transient parallel build issue. Usually resolves on retry. If persistent, may need to reduce build parallelism in `build/cake/build-and-package.cake`.

### Identifying Failing Package from Build Logs
Look for the `.csproj` path in error messages:
```
[C:\...\generated\{groupId}.{artifactId}\{groupId}.{artifactId}.csproj::TargetFramework=net10.0-android36.0]
```
The `{groupId}.{artifactId}` maps to the Maven coordinates and customization folder.

## Validation Commands
```bash
dotnet cake utilities.cake -t=namespace-check
dotnet cake utilities.cake -t=spell-check  
dotnet cake --target=metadata-verify
dotnet cake --target=binderate-config-verify
```

## Internal Documentation
- **`BUILDING.md`**: Full build prerequisites and setup
- **`docs/development-tips.md`**: Workflow tips, release procedures
- **`docs/artifact-list.md`**: Complete Maven → NuGet mappings

## External Resources
- [.NET for Android Docs](https://learn.microsoft.com/en-us/dotnet/android/)
- [AndroidX Release Notes](https://developer.android.com/jetpack/androidx/versions/stable-channel)
- [Google Play Services Release Notes](https://developers.google.com/android/guides/releases)
- [Java Interop Troubleshooting](https://github.com/dotnet/java-interop/wiki/Troubleshooting-Android-Bindings-Issues)
