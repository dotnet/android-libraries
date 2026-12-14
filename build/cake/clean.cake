// Clean up the output directories
Task ("clean")
    .Does (() =>
{
    if (DirectoryExists ("./externals"))
        DeleteDirectory ("./externals", new DeleteDirectorySettings { Recursive = true, Force = true });

    if (DirectoryExists ("./generated"))
        DeleteDirectory ("./generated", new DeleteDirectorySettings { Recursive = true, Force = true });

    if (DirectoryExists ("./externals-servicing"))
        DeleteDirectory ("./externals-servicing", new DeleteDirectorySettings { Recursive = true, Force = true });

    if (DirectoryExists ("./generated-servicing"))
        DeleteDirectory ("./generated-servicing", new DeleteDirectorySettings { Recursive = true, Force = true });

    CleanDirectories ("./**/packages");
});
