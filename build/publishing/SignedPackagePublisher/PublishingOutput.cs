using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using Microsoft.DotNet.Build.Manifest;

namespace SignedPackagePublisher;

public sealed record ManifestIdentity(
	string RepositoryName,
	string BuildNumber,
	string Branch,
	string Commit,
	string AzureCollectionUri,
	string AzureProject,
	int AzureBuildId,
	int AzureDefinitionId,
	string AzureRepositoryUri);

public sealed record InventoryDocument(
	int SchemaVersion,
	IReadOnlyList<PackageInventoryEntry> Packages);

[JsonSourceGenerationOptions(
	WriteIndented = true,
	PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
	UseStringEnumConverter = true)]
[JsonSerializable(typeof(InventoryDocument))]
internal sealed partial class InventoryJsonContext : JsonSerializerContext;

public static class PublishingOutput
{
	public static async Task WriteInventoryAsync(
		string path,
		IReadOnlyList<SignedPackage> packages,
		CancellationToken cancellationToken)
	{
		EnsureParentDirectory(path);
		PackageInventoryEntry[] inventory = packages
			.OrderBy(package => package.Id, StringComparer.OrdinalIgnoreCase)
			.ThenBy(package => package.Version)
			.ThenBy(package => package.RelativePath, StringComparer.Ordinal)
			.Select(package => new PackageInventoryEntry(
				package.RelativePath,
				package.FileName,
				package.Sha256,
				package.Id,
				package.Version.ToNormalizedString()))
			.ToArray();
		var document = new InventoryDocument(2, inventory);
		await using FileStream stream = File.Create(path);
		await JsonSerializer.SerializeAsync(
			stream,
			document,
			InventoryJsonContext.Default.InventoryDocument,
			cancellationToken);
		await stream.WriteAsync("\n"u8.ToArray(), cancellationToken);
	}

	public static void StagePackages(string outputDirectory, IReadOnlyList<SignedPackage> packages)
	{
		Directory.CreateDirectory(outputDirectory);
		foreach (SignedPackage package in packages)
		{
			string destination = Path.Combine(
				outputDirectory,
				$"{package.Id}.{package.Version.ToNormalizedString()}.nupkg");
			File.Copy(package.SourcePath, destination, overwrite: false);
		}
	}

	public static void WriteManifest(
		string path,
		ManifestIdentity identity,
		IReadOnlyList<SignedPackage> packages,
		int listenableFutureMajorVersion,
		bool registerServicingPackages = false)
	{
		var build = new BuildModel(new BuildIdentity {
			PublishingVersion = PublishingInfraVersion.V3,
			Name = identity.RepositoryName,
			BuildId = identity.BuildNumber,
			Branch = identity.Branch,
			Commit = identity.Commit,
			IsStable = true,
			IsReleaseOnlyPackageVersion = false,
			InitialAssetsLocation = $"{identity.AzureCollectionUri.TrimEnd('/')}/{identity.AzureProject}/_apis/build/builds/{identity.AzureBuildId}/artifacts",
			AzureDevOpsAccount = GetAzureDevOpsAccount(identity.AzureCollectionUri),
			AzureDevOpsProject = identity.AzureProject,
			AzureDevOpsBuildNumber = identity.BuildNumber,
			AzureDevOpsRepository = identity.AzureRepositoryUri,
			AzureDevOpsBranch = identity.Branch,
			AzureDevOpsBuildId = identity.AzureBuildId,
			AzureDevOpsBuildDefinitionId = identity.AzureDefinitionId,
		});

		IEnumerable<SignedPackage> registeredPackages = packages
			.Where(package => !IsExcludedFromManifest(package, listenableFutureMajorVersion))
			.GroupBy(package => package.Id, StringComparer.OrdinalIgnoreCase)
			.Select(versions => SelectManifestVersion(versions, registerServicingPackages));

		foreach (SignedPackage package in registeredPackages)
		{
			var asset = new PackageArtifactModel {
				Id = package.Id,
				Version = package.Version.ToNormalizedString(),
				NonShipping = false,
			};
			asset.Attributes["Category"] = "Package";
			build.Artifacts.Packages.Add(asset);
		}

		EnsureParentDirectory(path);
		File.WriteAllText(path, build.ToXml().ToString(SaveOptions.DisableFormatting));
	}

	// BAR identifies assets by package ID only. ListenableFuture 1.0.0.x (config.json) and
	// 9999.0.0.x (listenablefuture-empty) have the same ID, so register only the selected one.
	private static bool IsExcludedFromManifest(SignedPackage package, int listenableFutureMajorVersion)
		=> package.Id.Equals("Xamarin.Google.Guava.ListenableFuture", StringComparison.OrdinalIgnoreCase)
			&& package.Version.Major != listenableFutureMajorVersion;

	// BAR identifies assets by package ID only, and servicing packages reuse the IDs of newer packages.
	private static SignedPackage SelectManifestVersion(IEnumerable<SignedPackage> versions, bool registerServicingPackages)
		=> registerServicingPackages
			? versions.OrderBy(package => package.Version).First()
			: versions.OrderBy(package => package.Version).Last();

	private static void EnsureParentDirectory(string path)
	{
		string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
		if (directory is not null)
			Directory.CreateDirectory(directory);
	}

	private static string GetAzureDevOpsAccount(string collectionUri)
	{
		var uri = new Uri(collectionUri);
		if (uri.Host.Equals("dev.azure.com", StringComparison.OrdinalIgnoreCase))
			return uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).First();

		return uri.Host.Split('.', StringSplitOptions.RemoveEmptyEntries).First();
	}
}
