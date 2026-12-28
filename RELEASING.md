# Releasing

How a change reaches nuget.org and npm. No API key or token is stored anywhere; publishing uses nuget.org and npm
trusted publishing.

## Flow

```mermaid
sequenceDiagram
    autonumber
    actor Dev as Contributor
    actor M as Maintainer
    participant GH as GitHub
    participant CI as ci workflow
    participant RW as release workflow
    participant NG as nuget.org

    Dev->>GH: Pull request to main
    GH->>CI: test, format check, pack
    CI-->>GH: required check "dotnet"
    M->>GH: Squash-merge
    M->>GH: Create release with tag vX.Y.Z on main
    GH->>RW: push tag v*
    RW->>RW: Fail unless the tag is on main and CHANGELOG.md has the version
    RW->>RW: dotnet test, then dotnet pack -p:Version=X.Y.Z
    RW-->>M: Waits for "nuget" environment approval
    M->>RW: Approve
    RW->>NG: NuGet/login trades the GitHub OIDC token for a 1-hour key
    RW->>NG: dotnet nuget push (skip duplicates)
```

## The .NET packages (tag `vX.Y.Z`)

### Before tagging

1. Move entries from `PublicAPI.Unshipped.txt` to `PublicAPI.Shipped.txt` (previews before 1.0.0 may keep them
   unshipped).
2. Rename `[Unreleased]` in `CHANGELOG.md` to the version and date, and add a fresh `[Unreleased]`.
3. Merge that change to `main`.

## The Angular package (tag `npm-vX.Y.Z`)

1. Set the version in `npm/lib/package.json`, and rename `[Unreleased]` in `npm/CHANGELOG.md` to it.
2. Run `npm run api:update` in `npm/` if the public surface changed, and merge to `main`.
3. Create a release with tag `npm-vX.Y.Z` on `main`. `release-npm.yml` refuses a tag that is not on `main`, does not
   match the package version or has no changelog section, runs every check, then waits for the `npm` environment.

## The JavaScript core (tag `core-vX.Y.Z`)

`@masonlab/ng-lookups` depends on `@masonlab/lookups`, so release the core first when the Angular package needs a new
version of it. Set the version in `npm/core/package.json`, rename `[Unreleased]` in `npm/core/CHANGELOG.md`, merge,
then create a release with tag `core-vX.Y.Z` on `main`. `release-core.yml` runs the same checks as `release-npm.yml`
and waits for the `npm` environment.

## The Dart packages (tags `masonlab_lookups-vX.Y.Z`, `masonlab_lookups_http-vX.Y.Z`, `masonlab_lookups_dio-vX.Y.Z`)

The three are released together with the same version. Set `version` in each `dart/*/pubspec.yaml` (and the
`masonlab_lookups` constraint in the other two), rename `[Unreleased]` in each package's `CHANGELOG.md`, merge, then
create a release with tag `masonlab_lookups-vX.Y.Z` on `main`. Once that version is on pub.dev, tag the http and Dio
packages. `release-dart.yml` checks the tag against the pubspec and changelog, runs the checks again, and publishes
through pub.dev automated publishing in the `pub.dev` environment.

The first version of each package is published by hand (`dart pub publish` in its folder), because pub.dev turns on
automated publishing only for a package that exists. Then, for each package on pub.dev: Admin, enable publishing from
GitHub Actions for `masonlab-one/lookups` with tag pattern `<package>-v{{version}}` and environment `pub.dev`, and
transfer it to the `masonlab.one` publisher.

## Guards

- `main` is protected: no force-push, no deletion, pull request and the `dotnet` check required.
- The release workflow refuses tags that are not on `main` or have no section in `CHANGELOG.md`.
- The `nuget`, `npm` and `pub.dev` environments need a maintainer's approval before anything is published.
- A version on nuget.org cannot be deleted, only unlisted, npm allows unpublishing only for 72 hours, and
  pub.dev allows no unpublishing at all (only retracting within 7 days). Use a new
  version to fix a bad release.
- After a release is published, the `issues` workflow comments the version on every issue fixed in it and closes them.
