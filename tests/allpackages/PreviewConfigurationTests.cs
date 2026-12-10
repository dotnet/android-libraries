using System.Xml;
using NUnit.Framework;

namespace AllPackagesTests;

[TestFixture]
[Category ("Android")]
public class PreviewConfigurationTests
{
	[TestCase ("<Project/>")]
	[TestCase ("<Project><ItemGroup><PackageReference Include='Microsoft.Android' Version='37.99.0'/></ItemGroup></Project>")]
	public void TestAppsUsePinnedAndroidPackage (string projectXml)
	{
		var root = Directory.CreateTempSubdirectory ("android-libraries-test-");
		try {
			Directory.CreateDirectory (Path.Combine (root.FullName, "eng"));
			File.WriteAllText (Path.Combine (root.FullName, "eng", "Versions.props"), """
				<Project><PropertyGroup><MicrosoftAndroidVersion>37.99.0-preview.1.795</MicrosoftAndroidVersion></PropertyGroup></Project>
				""");
			var project = new XmlDocument ();
			project.LoadXml (projectXml);
			AndroidLibraries.Tests.TestNuGetConfig.PinAndroidPackage (project, root.FullName);
			var references = project.SelectNodes ("/Project/ItemGroup/PackageReference[@Include='Microsoft.Android']")!;
			Assert.That (references.Count, Is.EqualTo (1));
			Assert.That (references [0]!.Attributes! ["Version"]!.Value, Is.EqualTo ("37.99.0-preview.1.795"));
		} finally {
			root.Delete (true);
		}
	}

	[Test]
	public async Task ConfigSuffixAppliesOnlyToPublishedArtifacts ()
	{
		var file = Path.GetTempFileName ();
		try {
			File.WriteAllText (file, """
				[{
				  "nugetVersionSuffix": "-net12.0-preview",
				  "artifacts": [
				    { "nugetVersion": "1.2.3" },
				    { "nugetVersion": "4.5.6", "dependencyOnly": true }
				  ]
				}]
				""");
			var config = (await BinderatorConfigFileParser.ParseConfigurationFile (file)).Single ();
			Assert.That (config.Artifacts.Select (a => a.NugetVersion),
				Is.EqualTo (new [] { "1.2.3-net12.0-preview", "4.5.6" }));
		} finally {
			File.Delete (file);
		}
	}

	[Test]
	public void TestRestoreIncludesRootFeedsAndMappings ()
	{
		var root = Directory.CreateTempSubdirectory ("android-libraries-test-");
		try {
			var common = Directory.CreateDirectory (Path.Combine (root.FullName, "tests", "common"));
			File.WriteAllText (Path.Combine (common.FullName, "NuGet.config"), """
				<configuration>
				  <packageSources><clear/><add key="Local Output" value="../output"/></packageSources>
				  <packageSourceMapping>
				    <packageSource key="dotnet-public"><package pattern="Microsoft.Android.*"/></packageSource>
				  </packageSourceMapping>
				  <config><add key="globalPackagesFolder" value="../packages"/></config>
				</configuration>
				""");
			File.WriteAllText (Path.Combine (root.FullName, "NuGet.config"), """
				<configuration><packageSources><clear/>
				  <add key="dotnet12" value="https://example.com/dotnet12/index.json"/>
				  <add key="darc-pub-test" value="https://example.com/darc-pub-test/index.json"/>
				</packageSources></configuration>
				""");
			var output = Directory.CreateDirectory (Path.Combine (root.FullName, "output", "tests"));
			AndroidLibraries.Tests.TestNuGetConfig.Write (root.FullName, Path.Combine ("output", "tests"));
			var config = new XmlDocument ();
			config.Load (Path.Combine (output.FullName, "NuGet.config"));
			foreach (var key in new [] { "dotnet12", "darc-pub-test" }) {
				Assert.That (config.SelectSingleNode ($"/configuration/packageSources/add[@key='{key}']"), Is.Not.Null);
				Assert.That (config.SelectSingleNode ($"/configuration/packageSourceMapping/packageSource[@key='{key}']/package[@pattern='Microsoft.Android.*']"), Is.Not.Null);
			}
			Assert.That (config.SelectSingleNode ("/configuration/packageSources/add[@key='Local Output']/@value")!.Value, Is.EqualTo (".."));
		} finally {
			root.Delete (true);
		}
	}
}
