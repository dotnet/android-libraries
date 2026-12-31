// Builds servicing/config.json. See "Servicing Packages" in docs/development-tips.md.

var servicing_config_file = "./servicing/config.json";
var servicing_solution_file = "./generated-servicing/Servicing.sln";

// Runs `binderator` for servicing/config.json
Task ("binderate-servicing")
    .IsDependentOn ("javadocs-gps")
    .Does (() =>
{
    EnsureDirectoryExists ("./output");

    // Use the same branch-wide 'nugetVersionSuffix' as config.json
    var main_config = System.Text.Json.Nodes.JsonNode.Parse (System.IO.File.ReadAllText ("./config.json")).AsArray () [0];
    var servicing_configs = System.Text.Json.Nodes.JsonNode.Parse (System.IO.File.ReadAllText (servicing_config_file)).AsArray ();
    var servicing_config = servicing_configs [0];
    var suffix = (string) main_config ["nugetVersionSuffix"];
    if (!string.IsNullOrEmpty (suffix)) {
        servicing_config ["nugetVersionSuffix"] = suffix;

        // Use the local preview for matching pins. Other dependency-only entries still use published packages.
        foreach (var dependency in servicing_config ["artifacts"].AsArray ().Where (a => (bool?) a ["dependencyOnly"] == true)) {
            var version = (string) dependency ["nugetVersion"];
            if (!string.IsNullOrEmpty (version) && main_config ["artifacts"].AsArray ().Any (a =>
                (bool?) a ["dependencyOnly"] != true &&
                (string) a ["groupId"] == (string) dependency ["groupId"] &&
                (string) a ["artifactId"] == (string) dependency ["artifactId"] &&
                (string) a ["version"] == (string) dependency ["version"] &&
                (string) a ["nugetId"] == (string) dependency ["nugetId"] &&
                (string) a ["nugetVersion"] == version)) {
                dependency ["nugetVersion"] = version + suffix;
            }
        }
    }

    var configFile = MakeAbsolute (new FilePath ("./output/servicing.config.json")).FullPath;
    System.IO.File.WriteAllText (configFile, servicing_configs.ToJsonString ());

    var args = new ProcessArgumentBuilder ()
        .Append ("binderate")
        .Append ("--config-file")
        .Append (configFile)
        .Append ("--base-path")
        .Append (MakeAbsolute (new DirectoryPath ("./")).FullPath);

    DotNetRun (binderator_project, args);

    // Format the targets files, the same as the 'binderate' task
    foreach (var targets in GetFiles ("./generated-servicing/**/*.targets")) {
        var xdoc = XDocument.Load (targets.FullPath);
        xdoc.Save (targets.FullPath);
    }
});

// Builds and packs the servicing NuGet packages into ./output/
Task ("nuget-servicing")
    .IsDependentOn ("binderate-servicing")
    .Does (() =>
{
    // The 'nuget' task can put a published package (for example Xamarin.AndroidX.Work.Runtime 2.12.0) into the
    // global packages folder, and NuGet uses that copy before it looks at ./output. The package in ./output can
    // have the same version but newer dependencies, which causes NU1107. Thus use a separate packages folder.
    var packages_path = MakeAbsolute ((DirectoryPath)"./externals-servicing/.nuget/packages/").FullPath;

    var build_settings = new DotNetMSBuildSettings ()
        .SetConfiguration (CONFIGURATION)
        .EnableBinaryLogger ($"./output/libs-servicing.{CONFIGURATION}.binlog")
        .WithProperty ("Verbosity", VERBOSITY.ToString ())
        // Some dependencies (for example Xamarin.AndroidX.Room.Runtime.Android) are not on dotnet-public.
        // The 'nuget' task packs them into ./output, so run it first.
        .WithProperty ("RestoreAdditionalProjectSources", MakeAbsolute ((DirectoryPath)"./output/").FullPath)
        .WithProperty ("RestorePackagesPath", packages_path);
    // Serialize Windows project builds because dependent bindings access shared .aar files, the same as 'libs'.
    if (IsRunningOnWindows ())
        build_settings.SetMaxCpuCount (1);
    build_settings.NodeReuse = false;

    DotNetBuild (servicing_solution_file, new DotNetBuildSettings { MSBuildSettings = build_settings });

    var pack_settings = new DotNetMSBuildSettings ()
        .SetConfiguration (CONFIGURATION)
        .EnableBinaryLogger ($"./output/nuget-servicing.{CONFIGURATION}.binlog")
        .WithProperty ("NoBuild", "true")
        .WithProperty ("RestoreAdditionalProjectSources", MakeAbsolute ((DirectoryPath)"./output/").FullPath)
        .WithProperty ("RestorePackagesPath", packages_path)
        .WithProperty ("PackageOutputPath", MakeAbsolute ((DirectoryPath)"./output/").FullPath)
        .WithTarget ("Pack");
    pack_settings.NodeReuse = false;

    DotNetBuild (servicing_solution_file, new DotNetBuildSettings { MSBuildSettings = pack_settings });

    // nuget-diff.cake compares each servicing package with the package it services (for example 120.0.0.1 with 120.0.0)
    var servicing_config = System.Text.Json.Nodes.JsonNode.Parse (System.IO.File.ReadAllText (servicing_config_file)).AsArray () [0];
    foreach (var artifact in servicing_config ["artifacts"].AsArray ()) {
        if ((bool?) artifact ["dependencyOnly"] == true)
            continue;

        var nuget_id = (string) artifact ["nugetId"];
        var nuget_version = (string) artifact ["nugetVersion"];
        var base_version = string.Join (".", nuget_version.Split ('.').Take (3));

        var packages = GetFiles ($"./output/{nuget_id}.{nuget_version}*.nupkg");
        if (packages.Count != 1)
            throw new Exception ($"Expected one servicing package for {nuget_id} {nuget_version}, found {packages.Count}.");

        System.IO.File.WriteAllText (packages.Single ().FullPath + ".baseversion", base_version);
    }
});
