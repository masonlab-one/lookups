# Contributing

Thanks for helping. A few rules keep the package small and dependable:

1. **Dependencies.** `MasonLab.Lookups` depends only on `Microsoft.Extensions.*` abstractions,
   `MasonLab.Lookups.AspNetCore` adds only `Microsoft.AspNetCore.OpenApi`, and `MasonLab.Lookups.EntityFrameworkCore`
   adds only `Microsoft.EntityFrameworkCore`. `@masonlab/lookups` has no dependencies, and the Angular package adds
   only Angular, RxJS and `@masonlab/lookups`. Open an issue before adding one. `MasonLab.Lookups` and
   `MasonLab.Lookups.AspNetCore` must stay trim- and AOT-safe; the EF Core package follows EF Core's own support.
2. **Tests first.** Every behaviour change comes with a test in `tests/`, run on every target framework.
3. **Public API.** The public surface is tracked in `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` under
   `src/`. A build fails if you add, change or remove a public member without updating them. To add new entries, run:

   ```sh
   dotnet format analyzers src/MasonLab.Lookups --diagnostics RS0016
   ```

   Removing or changing a shipped entry is a breaking change. The npm packages' surfaces are tracked in
   `npm/etc/ng-lookups.api.md` and `npm/core/etc/lookups.api.md`; run `npm run api:update` in `npm/` after
   changing them.
4. **One type per file.** Each file in `src/` (and in `npm/lib/src/` and `npm/core/src/`) holds one type or
   function, named like the file. A test checks it.
5. **Docs.** A change to behaviour updates `docs/`, the README and `CHANGELOG.md` (under `[Unreleased]`) in the
   same pull request.
6. **Link the issue.** Write `For #16` on its own line in the pull request, not `Fixes #16`: an issue closes when the
   release with its fix is published, not at merge.

No contributor licence agreement is needed: contributions are accepted under the project's MIT OR Apache-2.0 licence.

## Reporting security issues

See [SECURITY.md](SECURITY.md). Please don't open a public issue.

## Build and test

You need the .NET 11 SDK (it builds the .NET 10 target too) and Node.js 24.

```sh
dotnet test
cd npm && npm ci && npm test && npm run lint && npm run build
```

The .NET build treats warnings as errors, and `dotnet format --verify-no-changes` must be clean. In `npm/`,
`npm run format:check`, `npm run typecheck`, `npm run api` and `npm run lint:package` must pass too.

One eviction test also runs against Redis when `LOOKUPS_TEST_REDIS` names a server; CI always sets it:

```sh
docker run -d --rm -p 6379:6379 redis:8
LOOKUPS_TEST_REDIS=localhost:6379 dotnet test
```

## Releasing (maintainers)

The full release flow, with the checks each step runs, is in [RELEASING.md](https://github.com/masonlab-one/lookups/blob/main/RELEASING.md).
