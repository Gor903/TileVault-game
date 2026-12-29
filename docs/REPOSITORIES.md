# The two repositories

| Repository | Holds |
| --- | --- |
| `Gor903/TileVault-game` (this one) | the code, tests, build workflows and the privacy page's source |
| `Gor903/TileVault` (public) | the privacy page, store pictures, and this repository as the `game` submodule |

The released game still links to `https://tilevault-privacy.gor-beglaryan-rw.workers.dev/`
(`AdSettings.cs`). Keep that page up while a version that uses it is installed.

**Edit the privacy page here**, in `docs/publishing/privacy/`. The `publish` workflow copies it
to `Gor903/TileVault` and moves the `game` submodule. Store pictures are kept only in `Gor903/TileVault`.

That needs a deploy key which can write to `Gor903/TileVault`: the public half added there with write
access, the private half stored here as the secret `PUBLIC_DEPLOY_KEY`. Without the secret the
workflow only warns.
