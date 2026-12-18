using System.Xml.Linq;

namespace AndroidLibraries.Tests;

static class TestNuGetConfig
{
	public static void Write (string baseDirectory, string testDirectory)
	{
		var destination = Path.GetFullPath (Path.Combine (baseDirectory, testDirectory));
		var config = XDocument.Load (Path.Combine (baseDirectory, "tests", "common", "NuGet.config"));
		config.Descendants ("add").Single (e => e.Attributes ("key").Single ().Value == "Local Output")
			.SetAttributeValue ("value", Path.GetRelativePath (destination, Path.Combine (baseDirectory, "output")));
		config.Descendants ("add").Single (e => e.Attributes ("key").Single ().Value == "globalPackagesFolder")
			.SetAttributeValue ("value", Path.GetRelativePath (destination, Path.Combine (baseDirectory, "output", "tests", "packages")));

		var root = XDocument.Load (Path.Combine (baseDirectory, "NuGet.config"));
		var sources = config.Descendants ("packageSources").Single ();
		var mappings = config.Descendants ("packageSourceMapping").Single ();
		var externalMapping = mappings.Elements ().Single (e => e.Attributes ("key").Single ().Value == "dotnet-public");
		var existingKeys = sources.Elements ("add").Select (s => s.Attributes ("key").Single ().Value).ToHashSet ();

		foreach (var source in root.Descendants ("packageSources").Elements ("add")) {
			var key = source.Attributes ("key").Single ().Value;
			if (!existingKeys.Add (key))
				continue;

			sources.Add (new XElement (source));
			var mapping = new XElement (externalMapping);
			mapping.SetAttributeValue ("key", key);
			mappings.Add (mapping);
		}

		config.Save (Path.Combine (destination, "NuGet.config"));
	}
}
