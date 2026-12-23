using AndroidBinderator;
using MavenNet.Models;
using Xunit;

namespace Xamarin.AndroidBinderator.Tests;

public class ConfigUpdaterTests
{
	[Theory]
	[InlineData ("2.61", "2.61.0", "2.60.1", "2.61")]
	[InlineData ("2.61", "2.61.0", "2.61.0", "2.61")]
	[InlineData ("2.61", "2.61.0", "2.61", "2.61.0")]
	[InlineData ("33.1.0-android", "33.1.0-android", "33.0.0-android", "33.1.0-android")]
	public void GetLatestVersionKeepsUpstreamSpelling (string expectedRaw, string expectedParsed, params string[] versions)
	{
		var latest = ConfigUpdater.GetLatestVersion (new Artifact ("artifact", "group", versions));

		Assert.NotNull (latest);
		Assert.Equal (expectedRaw, latest.Value.Raw);
		Assert.Equal (expectedParsed, latest.Value.Parsed.ToString ());
	}
}
