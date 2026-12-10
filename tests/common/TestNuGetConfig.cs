using System.Xml;

namespace AndroidLibraries.Tests;

static class TestNuGetConfig
{
	public static void Write (string baseDirectory, string testDirectory)
	{
		var destination = Path.GetFullPath (Path.Combine (baseDirectory, testDirectory));
		var config = new XmlDocument ();
		config.Load (Path.Combine (baseDirectory, "tests", "common", "NuGet.config"));
		config.SelectSingleNode ("/configuration/packageSources/add[@key='Local Output']/@value")!.Value =
			Path.GetRelativePath (destination, Path.GetFullPath (Path.Combine (baseDirectory, "output")));
		config.SelectSingleNode ("/configuration/config/add[@key='globalPackagesFolder']/@value")!.Value =
			Path.GetRelativePath (destination, Path.GetFullPath (Path.Combine (baseDirectory, "output", "tests", "packages")));

		var root = new XmlDocument ();
		root.Load (Path.Combine (baseDirectory, "NuGet.config"));
		var sources = config.SelectSingleNode ("/configuration/packageSources")!;
		var mappings = config.SelectSingleNode ("/configuration/packageSourceMapping")!;
		var externalMapping = config.SelectSingleNode ("/configuration/packageSourceMapping/packageSource[@key='dotnet-public']")!;
		var existingKeys = sources.SelectNodes ("add")!.Cast<XmlElement> ().Select (s => s.GetAttribute ("key")).ToHashSet ();

		foreach (XmlElement source in root.SelectNodes ("/configuration/packageSources/add")!) {
			var key = source.GetAttribute ("key");
			if (!existingKeys.Add (key))
				continue;

			sources.AppendChild (config.ImportNode (source, true));
			var mapping = (XmlElement) externalMapping.CloneNode (true);
			mapping.SetAttribute ("key", key);
			mappings.AppendChild (mapping);
		}

		config.Save (Path.Combine (destination, "NuGet.config"));
	}
}
