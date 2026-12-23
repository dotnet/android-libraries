# Publishing signed packages through BAR

The `publish_signed_packages` stage consumes only the `nuget-signed` pipeline artifact produced by the existing Xamarin signing job. It reads each signed `.nupkg` identity and normalized version, stages every package, and creates an Arcade V3 manifest. Every inspected package and its SHA-256 is recorded in the deterministic `SignedPackagePublishingInventory` pipeline artifact.

BAR identifies assets by package ID only. `Xamarin.Google.Guava.ListenableFuture` has two builds with the same ID: `1.0.0.x` from `config.json` and `9999.0.0.x` from `source/com.google.guava/listenablefuture-empty`. The manifest registers only the version that the `BarListenableFutureMajorVersion` pipeline parameter selects. The default is `1`. To ship a new `9999.0.0.x`, queue a manual `main` build with this parameter set to `9999`, then gather that build with `darc gather-drop --id <BAR build ID>`; a later `main` build can replace it as the latest build on the channel. Both packages stay in the inventory and in the `PackageArtifacts` pipeline artifact.

Servicing packages from `servicing/config.json` have the same IDs as packages from `config.json`, but lower versions (for example, `Xamarin.GooglePlayServices.Ads.Lite` `120.0.0.1` and `124.0.0.x`). For each such ID, the manifest registers the highest version by default. To ship the servicing versions, queue a manual `main` build with the `BarRegisterServicingPackages` parameter set to `true`; the manifest then registers the lowest version. Gather that build with `darc gather-drop --id <BAR build ID>`. This build registers lower versions of these IDs on the channel, so a later normal `main` build must replace it as the latest build. See [Servicing Packages](development-tips.md#servicing-packages).

The manifest sets `BuildIdentity.IsStable=true` and uses Arcade's `PackageArtifactModel` with `Category=Package` and `NonShipping=false`. Arcade V3 therefore creates a repository/commit-specific Azure DevOps feed for stable shipping packages, marks that feed as isolated, and skips the channel's shared shipping feed. Downstream release tooling can gather the resulting BAR drop and select packages for NuGet.org; this stage does not publish directly to NuGet.org. The stage does not consume or register `output-windows`.

## One-time Azure DevOps setup

Publishing requires the following external setup:

1. Authorize the AndroidX pipeline to use the `Darc: Maestro Production` service connection.
2. Add an **Exclusive lock** check to that service connection. The stage sets `lockBehavior: sequential` so BAR registration and promotion remain serialized.
3. Configure the repository's `main` default channel in Darc to the intended public .NET 10 channel. Publishing uses Arcade's vendored `publish-using-darc.ps1` to publish through configured default channels. Until a default channel is configured, builds remain registered in BAR without publishing packages.

The stage uses the same real-sign condition as `build/ci/stage-sign-artifacts.yml`: non-PR `release/*` builds and non-scheduled `main` builds. PRs, scheduled builds, public validation, and all test-signed artifacts are excluded.

Publishing tools restore through `build/publishing/NuGet.config`, which adds `dotnet-eng` only for this isolated publishing surface. The repository-wide `NuGet.config` and normal Cake restore sources remain unchanged.

## Validate BAR registration without promotion

For a manual feature-branch run, set `RunBarValidation=true` and `BarValidationSignedBuildId` to a successful non-scheduled `main` or `release/*` AndroidX build containing `nuget-signed`. Validation mode rejects test-signed source builds, registers all real-signed assets in BAR, and omits the channel-promotion task from the compiled job. The validation build therefore remains unassociated with `.NET 10` and does not publish packages.
