# Configuration

[English](CONFIG.md) | [日本語](CONFIG.ja.md)

`<install-root>` means the actual user-selected installation directory (default `C:\Githubie`). The sole configuration is `config\githubie.json` under the parent of the running executable's `bin` directory.

## 2.0 user host

Use the [canonical user-host guide](USER_HOST.md) for 2.0 installation, paths, CLI/MCP registration, startup, security, uninstall and recovery. Binaries stay in `<install-root>`; mutable data is per user. The canonical machine JSON is shared; old machine databases/tokens are not imported. Re-register credentials. `configure codex|claude` registers a credential-free stdio command.

## 1.x reference and recovery

The following Service paths, direct token input and installation procedures describe 1.x. The 2.0 guide above takes precedence. Unchanged typed MCP tool argument/result schemas still apply to 2.0. Historical acceptance statements apply only to their stated versions.

Githubie reads strict `snake_case` JSON. Unknown properties, comments, and trailing commas are rejected. See [githubie.example.json](githubie.example.json).

The MCP repository settings tools operate on the registered values loaded from the configuration store. Their response is an explicit allowlist and does not expose credentials, local paths, GitHub identity, workflow inputs, or Moyai mappings.

## File Location

The only production configuration is `<install-root>\config\githubie.json`. Omission selects this file; another explicit path is rejected. The root is derived from the running executable's bin directory, independently of the current working directory; there is no profile or working-directory fallback.

## Root Properties

| Key | Required | Type | Default | Constraints and behavior |
| --- | --- | --- | --- | --- |
| `mcp_port` | Yes | integer | None | `1` through `65535`; the supplied example uses `45460` |
| `mcp_path` | Yes | string | None | Must start with `/`; the supplied example uses `/mcp` |
| `provider_authentication` | No | object | None | Moyai Provider Assertion trust, replay, and Project mapping settings. Used only when the server is started with `--moyai`; in the default standalone mode this section is ignored |
| `repositories` | Yes | object | None | Legacy import seed. On first database initialization these entries are imported into SQLite; later JSON changes are not re-imported |

## `provider_authentication` Properties

`issuer` must be a non-empty `moyai:` identifier. `protocol_version` is `1`; `assertion_lifetime_seconds` is 30–300 and `clock_skew_seconds` is 0–60. `trust_bundle_path` and `replay_database_path` must be distinct absolute paths. `projects` maps canonical Githubie repository IDs to unique, non-empty Moyai Project UUIDs. Claims never create or replace this administrator-owned mapping. A repository can also be mapped without editing this file: `github_repository_register` with `moyai_project_id`, or `github_repository_moyai_project_set`, stores the UUID with the repository registration after desktop approval and applies it immediately. The administrator mapping in this section takes precedence, and a UUID can be mapped to only one repository. The operating mode is chosen by the server command line, not by the presence of this section: without `--moyai` Githubie runs standalone and never validates assertions; with `--moyai` this section is required. A registered repository without a mapping (for example one just created with `github_repository_create`) does not stop the service: Moyai requests for it are rejected with `auth_project_mismatch`, direct calls follow `direct_connection`, and the startup log and `githubie config check --moyai` report it as a warning. In Moyai integration mode, a repository tool call that carries neither `Authorization` nor `X-Moyai-Operation-Id` is a direct local call, and the Moyai Consumer Contract value `direct_connection` decides it. With `--moyai` alone (`read_only`, the default), only tools whose scope is `repository.read` are allowed; other repository tools are rejected with `auth_assertion_missing`. With `--moyai --direct-unrestricted` (`unrestricted`), every repository tool is allowed, as in standalone mode, under the usual repository policy and interactive approvals. `require_assertion` (boolean, default `false`) set to `true` also rejects direct read-only calls unless `--direct-unrestricted` is given. A request that carries either header is always validated as a Moyai request and never falls back to direct handling. `github_provider_capabilities` reports `authentication.integration_mode` (`standalone` or `moyai`) and `authentication.direct_connection` (`read_only` or `unrestricted`), and the startup log records both.

The Trust Bundle is a strict snake-case JSON array of Moyai public signing keys. The replay database is a dedicated SQLite file initialized by the server. Updating either path or a Project mapping requires `config check` and a service restart.

## `repositories.<id>` Properties

Repository IDs follow the Itoguruma Project Inbox ID rule: stored IDs match `^[a-z][a-z0-9]*$` and contain at most 128 characters. Registration and rename inputs are normalized to invariant lowercase, and lookups are case-insensitive.
During upgrade, legacy IDs matching the former `^[A-Za-z0-9._-]+$` rule are migrated by removing `.`, `_`, and `-`, then converting the result to invariant lowercase. An ambiguous or invalid result stops startup instead of selecting a repository implicitly.

| Key | Required | Type | Default | Constraints and behavior |
| --- | --- | --- | --- | --- |
| `github_owner` | Yes | string | None | Non-empty GitHub user or organization |
| `github_repo` | Yes | string | None | Non-empty GitHub repository name |
| `local_root` | Yes | string | None | Existing local repository root; `.git` must exist and reparse points are rejected |
| `remote` | Yes | string | None | Git remote tried first by Git operations; the example uses `origin`. Its URL must point to the registered repository (`provider_remote_mismatch` otherwise). An empty value resolves the remote automatically by URL (ADR 0032). A tool call's `remote` argument takes precedence |
| `develop_branch` | Yes | string | None | Non-empty source branch of the allowed pull-request route |
| `main_branch` | Yes | string | None | Non-empty destination branch of the allowed pull-request route |
| `direct_push_branches` | Yes | string array | None | Branches accepted by `github_push` unless protected |
| `pull_branches` | Yes | string array | None | Branches accepted by `github_pull` |
| `protected_branches` | Yes | string array | None | Branches rejected by direct push |
| `tag_target_branch` | Yes | string | None | Branch whose HEAD may be tagged |
| `tag_pattern` | Yes | string | None | Valid regular expression applied to tag names |
| `merge_method` | Yes | string | None | One of `merge`, `squash`, or `rebase` |
| `require_clean_working_tree` | Yes | boolean | None | Rejects push when the working tree is not clean |
| `workflows` | No | object | `{}` | Allowlisted workflow filename/ID mapped to refs, input schemas, concurrency, and correlation timeout |
| `commit_author_name` / `commit_author_email` | No | string pair | None | Commit author identity stored per registered repository; supply both or neither |

Each workflow policy requires `allowed_refs`; inputs may use `string`, `boolean`, or `integer`, with `required`, `max_length` (1–4096), and `secret`. `max_concurrent` is 1–10 and `correlation_timeout_seconds` is 1–120. Policy changes through `github_repository_update` require desktop approval.

The initial pull-request route is `develop_branch` to `main_branch`. Registered routes can be changed through the approved `github_repository_settings_update` operation; clients may create pull requests only on a registered route.

Ordinary and selected local commits record changes only on the currently checked-out branch, including protected or arbitrary feature branches. No local-commit allowlist, direct-push permission or pull-request route is required. Repository/path validation, authentication, author identity and audit still apply. Detached HEAD, changed branch/HEAD and foreign index/ref locks reject the operation without redirecting it to another branch. Success returns `data.branch` and `data.commit_sha`; it never pushes. `github_push`, pull, PR merge and history rewriting retain their existing policies. See [ADR 0039](docs/adr/0039-current-branch-local-commits.md).


The repository source of truth is `<install-root>\data\githubie.db`. `github_repository_register` adds an existing local GitHub repository to that database at runtime. It derives `github_owner` and `github_repo` from the selected local remote, requires desktop approval, and applies safe branch-policy defaults. The selected remote must use `https://github.com/OWNER/REPOSITORY.git`; SSH remotes are rejected. A service restart is not required.

Registration accepts `commit_author_name` and `commit_author_email`. If omitted, Githubie copies valid repository-local `user.name` and `user.email` into the registration; it never relies on the service account's global Git configuration. `github_repository_update` can set both values for an existing registration after desktop approval. A legacy registration without stored values can still use valid repository-local Git configuration. If neither source supplies both values, `github_repository_commit` returns `author_identity_missing` before staging files.

At the first startup after upgrading, validated entries under `repositories` are imported transactionally. A migration marker prevents later startups from overwriting database changes with stale JSON. Keep the legacy JSON until migration and backup verification are complete; use repository management operations for later changes.

## Example

```json
{
  "mcp_port": 45460,
  "mcp_path": "/mcp",
  "provider_authentication": {
    "issuer": "moyai:instance-01",
    "trust_bundle_path": "C:\\Githubie\\config\\moyai-trust.json",
    "replay_database_path": "C:\\Githubie\\data\\moyai-replay.db",
    "projects": { "example": "11111111-1111-1111-1111-111111111111" }
  },
  "repositories": {
    "example": {
      "github_owner": "owner",
      "github_repo": "repository",
      "local_root": "C:\\src\\repository"
    }
  }
}
```

## Validation

`githubie.exe config check` validates JSON and any legacy import entries, including `local_root` and `.git`. Startup additionally initializes and reads SQLite. Use `githubie.exe repo list` and `doctor` to inspect the effective database-backed registrations.

## Personal Access Token

Never place tokens in JSON. `githubie.exe auth set <repository-id>` encrypts a token with DPAPI LocalMachine and stores it under `<install-root>\data\secrets`. See [Security](SECURITY.md).

## `local_commit_branches` (retired compatibility input)

`local_commit_branches` is retired. Legacy JSON arrays (for example `"local_commit_branches": ["develop"]`, or `[]`) are accepted for compatibility, discarded and omitted when saving. They grant no permission and are not exposed in Repository Settings. Existing unused SQLite columns are retained. New configurations must omit this key.

## Single operational configuration (2.1.0.0)

Only `<install-root>\config\githubie.json` is read and written. The `user_host` object contains `moyai_integration` (false), `direct_unrestricted` (false) and `autostart_enabled` (true); parentheses show omitted-field defaults. `direct_unrestricted=true` requires `moyai_integration=true`. Legacy mode flags may only repeat enabled JSON values. Old per-profile `githubie.json`, `host.json` and `startup.json` are ignored and never recreated or automatically merged.

`user_host.startup_update_enabled` (true) enables automatic installation of newer signed stable releases when the interactive MSI host starts. The tray settings window can change this value.

The shared startup preference applies to the current user's logon task (`Githubie.UserHost-<user SID>` in Task Scheduler) during setup/logon. Toggling it requires write permission to the canonical file and preserves other JSON settings; write/readback failure restores the previous task. Other users apply the preference on their next setup/logon. MSI installs default JSON only when absent and preserves existing settings on upgrade/uninstall. Inspect the canonical file before cutover: old 1.x readers do not understand the new `user_host` property. Do not overwrite an existing operational file with the example. See [ADR0041](docs/adr/0041-single-canonical-configuration.md) and [ADR0055](docs/adr/0055-logon-task-autostart.md). Profile identity, connection and database files are runtime data, not alternate configuration.

## Windows owner authentication (candidate 2.1.0.0)

Explicitly set `user_host.authentication_mode=windows_owner` in the sole JSON to trust Moyai/native callers authenticated as the same Windows owner. Omission selects `legacy` and preserves previous behavior. Fresh MSI default JSON explicitly selects `windows_owner`; existing JSON is never overwritten. This mode requires `--user-host` and is rejected by the legacy Service.

Every HTTP request requires schema1 discovery's `X-Githubie-Session` and `X-Githubie-Generation`. ES256 assertions, Issuer keys, Project signature scopes and legacy tokens are not required. Old Moyai/direct settings and trust assets are preserved but not used for authorization in this mode. Repository/branch policy, owner approval, external-service credentials and audit remain. The audit actor is the Windows owner SID.

Consumers verify the Provider version and explicit `github_provider_capabilities.authentication.owner_authentication` contract and target tool name before dispatch. Ordinary capability flags alone do not establish signature-free support. An Authorization header in owner mode returns403/`user_host_auth_mode_mismatch`; owner/generation rejection retains403/`user_host_owner_rejected`. No alternate-mode fallback or automatic unknown-outcome mutation replay is allowed.

See [Windows owner authentication v1](docs/specifications/windows-owner-authentication-v1.md) for exact fields/operations/errors and [ADR0042](docs/adr/0042-windows-owner-authentication.md) for the decision. This is a proposed contract/candidate; Moyai agreement, interoperability and normal rollout are separate gates. Do not apply it automatically to the installed configuration or delete existing keys, DBs or trust assets.

## PR publication source permission

`pr_publication_source_branches` is an optional repository string array, defaulting to empty (publication denied). Names must be unique valid exact local branches and the PR route must also match. It never changes ordinary commit or direct-push permission and never imports legacy `local_commit_branches`. See the [publication contract](docs/specifications/pr-source-publication.md) for registered settings updates and downgrade requirements.
