# Releasing

Releases are made by [release-please](https://github.com/googleapis/release-please). All `Ztrata*` packages share one version, because the CLI installs the templates, and the templates reference `Ztrata`, at exactly their own version.

1. Merge pull requests into `main` with [Conventional Commit](https://www.conventionalcommits.org) messages. When squash merging, this is normally the pull request title.
2. release-please opens a release pull request with the next version and changelog, and keeps it up to date.
3. Merge it. That tags the commit, creates a GitHub release, runs the tests, and publishes the packages to nuget.org.

`feat:` and `fix:` commits lead to a release, as do breaking changes (`feat!:`). Commits such as `chore:` or `ci:` do not, and neither do messages in any other format, which are also left out of the changelog.

If publishing fails, use **Re-run failed jobs** on the workflow run. Packages that were already pushed are skipped.

## Previews

While `prerelease` is `true` in `release-please-config.json`, every release is a preview: `0.1.0-preview.1`, `0.1.0-preview.2`, and so on. NuGet only offers these to people who ask for them, for example with `--prerelease`.

To release the stable version, set `prerelease` to `false` and merge that with the version in the commit message's footer:

```
chore: release 0.1.0

Release-As: 0.1.0
```

Later releases are then stable too. To start previews of the next version, set `prerelease` back to `true`.

Before 1.0.0, breaking changes increase the minor version. Use `Release-As: 1.0.0` to get to 1.0.0.

## One-time setup

- **nuget.org:** under **Trusted Publishing**, add a policy with repository owner `ztrata`, repository `dotnet`, workflow file `release.yml` and environment `nuget`. It must be allowed to push new packages.
- **GitHub environment:** create one named `nuget`. Add required reviewers to approve each publish, if you like.
- **GitHub variable:** set `NUGET_USER` to the nuget.org username (not the email address) of whoever created the policy.
- **GitHub secret:** set `RELEASE_PLEASE_TOKEN` to a fine-grained token for this repository that can read and write contents, issues and pull requests. Without it, CI doesn't run on release pull requests, and **Allow GitHub Actions to create and approve pull requests** must be on in the Actions settings.
