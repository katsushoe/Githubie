# Commands

[English](COMMANDS.md) | [日本語](COMMANDS.ja.md)

`<install-root>` means the actual user-selected installation directory (default `C:\Githubie`). The sole configuration is `config\githubie.json` under the parent of the running executable's `bin` directory.

## 2.0 user host

Use the [canonical user-host guide](USER_HOST.md) for 2.0 installation, paths, CLI/MCP registration, startup, security, uninstall and recovery. Binaries stay in `<install-root>`; mutable data is per user. Old Service settings/tokens are not imported: re-register repositories and credentials. `configure codex|claude` registers a credential-free stdio command.

## 1.x reference and recovery

The following Service paths, direct token input and installation procedures describe 1.x. The 2.0 guide above takes precedence. Unchanged typed MCP tool argument/result schemas still apply to 2.0. Historical acceptance statements apply only to their stated versions.

## Repository settings MCP tools

`github_repository_settings_get` returns the ten registered settings under `data.settings`: `direct_push_branches`, `protected_branches`, `pull_branches`, `tag_pattern`, `tag_target_branch`, `require_clean_working_tree`, `commit_author_name`, `commit_author_email`, `pull_request_routes`, and `pr_publication_source_branches`. Routes contain `source_branch` and `destination_branch` pairs. A null author means no registered author; it does not resolve local Git identity. The read requires `repository.read` and does not access Git or GitHub.

`github_repository_settings_update` takes `{ "repository": "id", "changes": { ... } }` and requires `repository.settings.write` plus interactive human approval. Omitted fields remain unchanged; explicit null, unknown fields, invalid types, and an empty changes object are rejected. Empty arrays explicitly replace a branch policy or `pull_request_routes` with an empty list, and false is preserved. `pull_request_routes` is an array of `{source_branch, destination_branch}` pairs. Author name and email must be supplied together. The legacy `github_repository_update` remains available with its original full-policy arguments.

Ordinary and selected local commits record changes only on the currently checked-out branch, including protected or arbitrary feature branches. No local-commit allowlist, direct-push permission or pull-request route is required. Repository/path validation, authentication, author identity and audit still apply. Detached HEAD, changed branch/HEAD and foreign index/ref locks reject the operation without redirecting it to another branch. Success returns `data.branch` and `data.commit_sha`; it never pushes. `github_push`, pull, PR merge and history rewriting retain their existing policies. See [ADR 0039](docs/adr/0039-current-branch-local-commits.md).

## Dedicated MCP client

`githubiemcp --help` and `githubiemcp --version` describe the client and its version. `githubiemcp status`, `tools`, `test`, `stdio`, and `call <tool> [<JSON> | --file <path>]` delegate to the corresponding `githubie mcp` commands. Other existing CLI operations such as `repo`, `issue`, and `auth` use the existing CLI dispatcher. Server lifecycle commands are rejected; start the service separately. Repository registration and token entry use the existing interactive UI, never command arguments or output. `--config` can specify only `<actual install root>/config/githubie.json`; a different path is rejected. The running service enforces the same allowlist, authorization, audit and approvals. Exit codes and output are inherited from the delegated command.

## CLI

Production commands use only `<install-root>\config\githubie.json`. `--config` may repeat that canonical path; alternative paths are rejected.

| Command | Result or state change |
| --- | --- |
| `githubie help` | Prints the command list |
| `githubie version` | Prints the CLI version |
| `githubie logs` | Prints the log directory |
| `githubie config check [--moyai]` | Validates JSON and legacy-import repository roots and `.git` directories for standalone mode; `--moyai` also requires `provider_authentication` and a Project UUID for every JSON repository |
| `githubie config show` | Prints the loaded port, path, and repository IDs |
| `githubie repo list` | Prints configured repository IDs |
| `githubie repo status <repository>` | Reads current branch, HEAD, ahead/behind, and working-tree state |
| `githubie repo description get <repository>` | Gets the repository description |
| `githubie repo description update <repository> <description>` | Updates the description; an empty string removes it |
| `githubie repo topics get <repository>` | Gets the repository topics |
| `githubie repo topics update <repository> <topic>...` | Replaces all topics with the given list; use `--clear` instead of topics to remove all |
| `githubie repo rename <old> <new>` | Atomically migrates repository configuration and its encrypted token to a new ID |
| `githubie issue list <repository> [--state open|closed]` | Lists issues, excluding pull requests; omitting state returns all states |
| `githubie issue get <repository> <number>` | Gets issue details; a pull-request number returns `IssueNotFound` |
| `githubie auth set <repository> [--console]` | Replaces the DPAPI-encrypted token using the foreground GUI, showing the registered project name and repository URL; only `--console` uses masked terminal input. The GUI has no time limit and waits until the token is entered or cancelled; closing the dialog without a response reports `[DIALOG_FAILED]`. Results: `[OK]`, `[CANCELLED]`, `[DIALOG_FAILED]`, `[SAVE_FAILED]`; failures return exit code 1. |
| `githubie auth test <repository>` | Calls GitHub with the stored token and reports authentication status |
| `githubie auth delete <repository>` | Deletes the stored token |
| `githubie mcp status` / `mcp test` | Sends MCP `initialize` and reports connectivity |
| `githubie mcp auth status codex` | Reads Githubie's enabled/auth status from `codex mcp list --json` as the invoking user. Requires Codex CLI on PATH, but no service configuration. Prints JSON only. Exit 0 means status retrieved (including unknown or disabled); 1 means not registered; 2 means execution failure, a 10-second timeout, or invalid output. Unknown is inconclusive. Raw client configuration, credentials, and stderr are not printed. |
| `githubie mcp tools` | Sends `tools/list` and prints the exposed definitions |
| `githubie mcp call <tool> [<arguments-json>]` | Calls any exposed MCP tool through the running server; arguments default to `{}` |
| `githubie mcp call <tool> --file <path>` | Calls an MCP tool with a JSON object read from a file |
| `githubie mcp call github_repository_stash_<push|list|apply|drop> --file <path>` | Stashes selected repository-relative paths (or all changes when `paths` is omitted), lists stashes, or applies/drops one by its full object ID using the same allowlist and audit path. |
| `githubie doctor` | Waits up to 30 seconds for service readiness, then reports configuration, Git, read-only service composition, token, and repository checks |
| `githubie start` / `stop` / `restart` / `status` | Changes or reads the Windows Service state |
| `githubie service install [--moyai [--direct-unrestricted]]` / `uninstall` / `status` | Registers, unregisters, or reads the Windows Service. The service runs standalone by default; `--moyai` registers it with `Githubie.Server.exe <config-path> --moyai` (Moyai integration mode, direct calls read-only), and `--moyai --direct-unrestricted` also lets header-less loopback clients use every repository tool |

Successful diagnostic commands print `[OK]`; failures print `[NG]` and return a nonzero exit code. Commands that query repository state derive branch, HEAD, ahead/behind, and cleanliness values from the configured local repository at call time.

`mcp call` prints the JSON-RPC response as JSON and returns a nonzero exit code for transport, JSON-RPC, MCP, or structured tool failures. It deliberately delegates to the running MCP server so CLI calls use the same allowlist, approvals, audit log, and safety policy as other MCP clients. Do not place secrets in tool arguments.

## Branch creation migration

`github_branch_create` requires `source`: a literal remote branch name or a full 40-character hexadecimal commit SHA. Old two-argument calls fail instead of selecting main/develop/HEAD. Missing source is an MCP argument error; blank/null source is `branch_source_invalid`; missing branch is `branch_not_found`; missing commit is `branch_source_not_found`. Resolution failures never create refs. Destination policy and permissions are unchanged. No checkout is performed. See [ADR 0026](docs/adr/0026-explicit-branch-source.md).

`github_local_branch_create` is a separate local-only operation. It requires an existing local branch name, tag name, or complete 40-character SHA already present in the local object database. It rejects dirty or conflicted worktrees, existing destination branches, remote-tracking refs, and unresolved sources. It does not change HEAD/worktree or contact a remote.

CLI: save the following object in `branch-create.json`, then run `githubie mcp call github_branch_create --file branch-create.json`. Replace `main` with a complete commit SHA when needed. Moyai callers must forward `source` without supplying defaults.

```json
{"repository":"example","branch":"develop","source":"main"}
```

## MCP Result Envelope

Every tool returns `{ ok, operation, repository, data, error }`. `ok` reflects the operation outcome. `data` is populated on success from local Git state, GitHub API state, configuration, or the server version as appropriate. `error` is populated on failure and includes a stable code documented in [Troubleshooting](TROUBLESHOOTING.md).

The error object also contains `common_code`, `outcome`, `retryable`, `suggested_action`, `correlation_id`, and `provider`. `outcome` is `not_executed`, `failed`, or `unknown`. `provider` preserves the Githubie-specific `code`, `diagnostic`, `exit_code`, and `recommendation`. `suggested_action` is a stable machine-readable value. A Push result with `outcome: "unknown"` uses `retryable: false` and `suggested_action: "check_status"`; callers must inspect remote status before attempting another Push. Existing `code`, `message`, `summary`, and diagnostic fields remain available for compatibility. When a GitHub REST API call fails, `diagnostic` contains the GitHub HTTP status and the response `message` (and `documentation_url` when present), sanitized and limited to 500 characters; credentials and request headers are never included. The same diagnostic and `correlation_id` are written to the audit log.

```json
{"ok":true,"operation":"github_branch_get","repository":"example","data":{"name":"develop","sha":"..."},"error":null}
```

```json
{"ok":false,"operation":"github_push","repository":"example","data":null,"error":{"code":"protected_branch"}}
```

## Read-only Tools

| Tool | Parameters | Data source and result |
| --- | --- | --- |
| `list_projects` | None | Registered repository IDs from the live allowlist; call before selecting a repository and immediately before `github_push` |
| `github_repository_status` | `repository` | Local/remote HEAD, ahead/behind, and working-tree state from Git; an unborn branch returns an empty local HEAD and zero divergence |
| `github_repository_diff` | `repository` | Working-tree diff for the registered repository |
| `github_repository_settings_get` | `repository` | Only the registered non-secret settings allowlist; reads the live in-memory registration and requires no Git or GitHub access |
| `github_repository_commit` | `repository`, `message` | Commit all changes on the current attached branch using the registered or repository-local author; return `branch`/`commit_sha`, or `author_identity_missing` before staging |
| `github_repository_commit_selected` | `repository`, `message`, `expected_head`, `patch` | Commit only the supplied patch on the current attached branch; reject staged changes or branch/HEAD races, preserve unselected edits and return `branch`/`commit_sha` |
| `github_repository_merge` | `repository`, `branch`, `expected_head`, `source_kind`, `source`, `expected_source_sha`, `fast_forward`, `message?`, `resolutions?` | Merge an explicit source (`source_kind` = `branch`, `remote_branch` such as `origin/main`, `tag` or `commit` with a 40-character SHA) into the checked-out local branch. Requires a clean working tree (including untracked files), an attached `branch` with `expected_head`, and a source resolving to `expected_source_sha`. `fast_forward` is `allow`, `never` or `only`. Never pushes. A conflict aborts by default without changing the working tree, index or HEAD and returns `merge_conflict` with the conflicted paths in `error.candidates`; it commits only when `resolutions` gives every conflicted path a `choice` of `current`, `source` or `content` (with the resolved full text). Branches in `protected_branches` are rejected. Returns `branch`, `commit_sha`, `parents`, `fast_forward`, `previous_head`, `source_sha` and `resolved_paths`. Errors: `merge_request_invalid`, `merge_source_not_found`, `expected_source_mismatch`, `expected_head_mismatch`, `current_branch_changed`, `detached_head`, `working_tree_dirty`, `nothing_to_merge`, `fast_forward_not_possible`, `merge_conflict`, `merge_resolution_invalid`, `protected_branch`. Requires Git 2.38 or later |
| `github_repository_description_get` | `repository` | Repository description from GitHub |
| `github_repository_topics_get` | `repository` | Repository topics from GitHub as `{owner, repo, topics[]}` |
| `github_workflow_run_get` | `repository`, `run_id` | Workflow run status and metadata without logs |
| `github_workflow_run_list` | `repository`, optional filters, `limit` | Up to 100 workflow runs without logs |
| `github_branch_list` | `repository` | Remote branches visible to the stored token |
| `github_branch_get` | `repository`, `branch` | The named remote branch and HEAD SHA; fails if absent |
| `github_branch_protection_get` | `repository`, `branch` | Read the GitHub classic exact-branch protection rule; see [contract](docs/specifications/github-branch-protection.md) |
| `github_branch_protection_update` | `repository`, `branch`, `edit`, `create_if_missing` | Update with Desktop approval and preservation checks |
| `github_branch_protection_delete` | `repository`, `branch` | Delete the classic rule with Desktop approval; rulesets remain separate |
| `github_provider_capabilities` | `repository` | Repository Contract operations supported by this Githubie instance, including `branch_switch`, `local_branch_create`, and `pr_create`. `repository_registered` tells whether the ID is registered. A well-formed unregistered ID still returns the host capabilities with `repository_registered: false` so `repository_create` can be checked before `github_repository_create`; a malformed ID returns `invalid_repository_id` |
| `github_pr_list` | `repository`, `state?`, `source?`, `destination?` | Pull requests matching the optional filters |
| `github_pr_get` | `repository`, `pull_request_number` | Pull-request metadata including actual `source_commit_sha` and nullable `draft`; see the [read/merge contract](docs/specifications/pr-merge-provider.md) |
| `github_issue_list` | `repository`, `state?` | Issues matching the optional state filter; excludes pull requests |
| `github_issue_get` | `repository`, `issue_number` | Issue metadata; rejects pull-request numbers |
| `github_pr_diff` | `repository`, `pull_request_number` | Diff and change statistics for an existing pull request |
| `github_pr_comment_list` | `repository`, `pull_request_number` | Conversation comments for an existing pull request |
| `github_tag_list` | `repository` | Repository tags visible through GitHub |
| `github_tag_get` | `repository`, `tag` | Tag and target details; fails if absent |
| `github_release_list` | `repository` | Releases and their assets |
| `github_release_get` | `repository`, `tag` | Release and asset details for a tag |
| `get_version` | None | Running Githubie Server version |

## State-changing Tools

| Tool | Parameters | State and constraints |
| --- | --- | --- |
| `github_repository_register` | `repository`, `local_root`, `remote?`, `develop_branch?`, `main_branch?`, `commit_author_name?`, `commit_author_email?`, `moyai_project_id?` | Registers after desktop approval, storing an explicit commit author or valid repository-local Git identity; then optionally stores a token in a separate foreground dialog. `moyai_project_id` (the Moyai `list_projects` id) maps the repository to its Moyai project, shown in the approval and effective immediately without editing `githubie.json` or restarting the service |
| `github_repository_moyai_project_set` | `repository`, `moyai_project_id` | After desktop approval, maps a registered repository to a Moyai Project UUID and applies it to the running service. Rejects an empty UUID (`invalid_moyai_project_id`), a UUID used by another repository or differing from the administrator mapping in `provider_authentication.projects` (`duplicate_moyai_project_id`), and an unregistered repository. The change is audited |
| `github_repository_create` | `repository`, `owner`, `name`, `visibility?`, `description?`, `local_root?`, `develop_branch?`, `main_branch?`, `commit_author_name?`, `commit_author_email?` | After desktop approval, creates a GitHub repository (`private` by default) under the token user or the `owner` organization with no initial commit. Uses the stored token for `repository` or asks for one in the token dialog. With `local_root`, sets an unconfigured `origin` to the new repository and registers it without a second prompt. Returns `repository_already_exists`, `permission_denied`, `authentication_failed`, `approval_denied`, `remote_already_configured`, or `token_unavailable` with GitHub's reason in `error.diagnostic`. Push the local history separately with `github_push` |
| `github_repository_update` | `repository`, branch policy fields, `commit_author_name?`, `commit_author_email?` | Updates branch policy and optional commit author after desktop approval; GitHub identity and paths remain unchanged |
| `github_repository_settings_update` | `repository`, `changes` | Applies only supplied allowlisted settings after desktop approval. `pull_request_routes` contains `{source_branch, destination_branch}` pairs; an empty array disables all routes. Success returns `data.settings`, actual `data.changed_fields`, and `data.approved: true`; failures make no partial update |
| `github_repository_unregister` | `repository` | Removes the entry from Githubie configuration and the live allowlist without deleting GitHub or local data |
| `github_repository_relocate` | `repository`, `local_root` | After desktop approval, changes only the registered local root and applies it without a restart. The new root must exist, contain Git metadata, have no junction or symlink in its path, and its registered remote (or, when the stored remote is empty, an HTTPS remote) must point to the registered GitHub repository; otherwise `reparse_point_detected`, `remote_mismatch`, `remote_https_required`, or `repository_not_registered`. Token, branch policy, commit author, and Moyai mapping are kept. CLI: `githubie repo relocate <repository> <local-root>` |
| `github_repository_rename` | `old_repository`, `new_repository` | Migrates configuration and encrypted token together; keeps the old ID usable if migration fails |
| `github_repository_description_update` | `repository`, `description` | Patches only `description`; empty string removes it; maximum 350 characters |
| `github_repository_topics_update` | `repository`, `topics[]` | Replaces all topics with the array (`PUT /topics`); an empty array removes all. Each topic is 1–50 lowercase letters, digits or hyphens starting with a letter or digit; at most 20, no duplicates. Invalid input returns `repository_topics_invalid` without calling GitHub. Same assertion scope as description update. Capability: `repository_topics` |
| `github_workflow_dispatch` | `repository`, `workflow`, `ref`, `inputs` | Dispatches only configured workflows and correlates exactly one new run |
| `github_fetch` | `repository` | Updates remote-tracking refs |
| `github_pull` | `repository`, `branch` | Fast-forwards an allowed branch; rejects divergent history |
| `github_branch_switch` | `repository`, `branch` | Switches the local checkout to an existing local branch. Rejects a dirty working tree; does not fetch or create branches. |
| `github_local_branch_create` | `repository`, `branch`, `source` (required) | Creates a local-only branch from an existing local branch, tag, or complete 40-character SHA. Rejects dirty/conflicted trees, invalid or missing sources, and duplicate destinations; leaves HEAD and checkout unchanged and performs no remote operation. |
| `github_push` | `repository` | Pushes the current allowed branch, creating it on the remote when absent and requiring fast-forward updates when present; rejects protected branches, dirty trees when configured, and no-op pushes |
| `github_branch_create` | `repository`, `branch`, `source` (required) | Creates an allowed branch from an explicit branch name or full 40-character commit SHA; no implicit source; conflicts when it already exists |
| `github_branch_delete` | `repository`, `branch` | Deletes an allowed non-protected branch |
| `github_pr_create` | `repository`, `title`, nullable `description`, `draft`, `source_branch?`, `destination_branch?` | Creates a pull request on an allowed repository route. Omitting both keeps the legacy `develop` to `main` route; one-sided or disallowed routes are rejected. A timeout or network error may leave the remote result uncertain; do not automatically retry, inspect the pull-request list first. |
| `github_pr_merge` | `repository`, `pull_request_number`, `merge_strategy?`, `message?`, `expected_source_commit_sha?` | Conditional merge; expected source SHA required in owner/Moyai mode. Already-merged is read-only reconciliation; unknown outcomes are never replayed. See the [read/merge contract](docs/specifications/pr-merge-provider.md) |
| `github_pr_close` | `repository`, `pull_request_number` | Closes an open, unmerged pull request; already-closed requests are unchanged |
| `github_pr_reopen` | `repository`, `pull_request_number` | Reopens a closed, unmerged pull request; already-open requests are unchanged |
| `github_pr_comment_create` | `repository`, `pull_request_number`, `body` | Adds a non-empty conversation comment to an existing pull request |
| `github_pr_review_approve` | `repository`, `pull_request_number`, `body?` | Approves an open pull request with an optional review body |
| `github_pr_review_request_changes` | `repository`, `pull_request_number`, `body` | Requests changes on an open pull request with a required review body |
| `github_tag_create` | `repository`, `tag`, `source`, `message?` | Creates an annotated tag from an explicit branch name or full 40-character commit SHA and persists the resulting remote tag object as the local tag ref; omission and invalid sources fail without a default fallback |
| `github_tag_delete` | `repository`, `tag` | Deletes a policy-compliant tag, or a GitHub placeholder tag (`untagged-` followed by 20 lowercase hex digits) that no published release uses (`tag_in_use_by_release`); returns `tag_not_found` when absent |
| `github_tag_push` | `repository`, `tag` | Pushes one existing local policy-compliant lightweight or annotated tag explicitly; never pushes all tags or overwrites a conflicting remote tag |
| `github_release_create` | `repository`, `tag`, `name`, `body?`, `draft`, `prerelease`, `assets` | Creates or resumes a matching draft, uploads all missing assets, then publishes only after success |
| `github_release_draft_delete` | `repository`, `release_id` | Deletes only the draft Release with the exact ID; published Releases and tags are preserved |
| `github_release_update` | `repository`, `release_id`, `name?`, `body?`, `draft?`, `prerelease?`, `tag_name?` | Updates explicitly supplied release fields; `tag_name` reattaches the release to an existing tag allowed by the tag policy |
| `github_release_asset_upload` | `repository`, `release_id`, `assets`, `replace_existing` | Adds up to ten approved assets; same-name replacement requires `replace_existing=true` |

Git operations that contact the remote (`github_repository_status`, `github_fetch`, `github_pull`, `github_push`, `github_tag_push`, `github_tag_create`, `github_history_rewrite`) accept an optional `remote` argument (Moyai's `gitRemoteName`). The remote is chosen as: the `remote` argument, then the registered remote name, then the only HTTPS remote whose URL points to the registered repository (with several, the one named `github-origin-https`). Named remotes are verified and never fall back. Failures return `provider_remote_not_found`, `provider_remote_ambiguous`, or `provider_remote_mismatch`; an SSH remote returns `provider_remote_not_found` with `error.provider.code` `remote_https_required`. `github_repository_diff` and `github_repository_commit` also accept `remote` but do not use it. `github_provider_capabilities` reports `remote_resolution` (`version` 1, `mode` `repository_url`). See ADR 0032.

`github_provider_capabilities` reports `pr_create: true` when PR creation is implemented. This is a provider operation capability, not confirmation that a particular route is allowlisted. `github_pr_create` remains bound to the Project assertion scope `provider.githubie.pull_request.write`; see ADR 0038.

## Audit Log

Each call records client, tool, repository, relevant branch/PR/tag/source fields, result, duration, and error code in `<install-root>\logs\githubie-yyyyMMdd.log`. Tokens, authorization headers, and raw error messages are excluded.

## Local commit execution

Local commits use a private-index commit-tree pipeline, Windows HEAD-file sharing guard and explicit-ref compare-and-swap. Other platforms fail closed with `atomic_not_supported`. Repository hooks and automatic signing are not run. In-progress merge/rebase/cherry-pick/revert operations require their explicit workflow. Ordinary commits include existing staged and worktree changes; selected commits require an empty real staging area. On pre-publication failure the real index and worktree remain unchanged. If ref publication succeeded but index installation cannot be recovered, `commit_result_unknown` requires inspection before another commit; do not retry automatically.

## Windows owner authentication (candidate 2.1.0.0)

Explicitly set `user_host.authentication_mode=windows_owner` in the sole JSON to trust Moyai/native callers authenticated as the same Windows owner. Omission selects `legacy` and preserves previous behavior. Fresh MSI default JSON explicitly selects `windows_owner`; existing JSON is never overwritten. This mode requires `--user-host` and is rejected by the legacy Service.

Every HTTP request requires schema1 discovery's `X-Githubie-Session` and `X-Githubie-Generation`. ES256 assertions, Issuer keys, Project signature scopes and legacy tokens are not required. Old Moyai/direct settings and trust assets are preserved but not used for authorization in this mode. Repository/branch policy, owner approval, external-service credentials and audit remain. The audit actor is the Windows owner SID.

Consumers verify the Provider version and explicit `github_provider_capabilities.authentication.owner_authentication` contract and target tool name before dispatch. Ordinary capability flags alone do not establish signature-free support. An Authorization header in owner mode returns403/`user_host_auth_mode_mismatch`; owner/generation rejection retains403/`user_host_owner_rejected`. No alternate-mode fallback or automatic unknown-outcome mutation replay is allowed.

See [Windows owner authentication v1](docs/specifications/windows-owner-authentication-v1.md) for exact fields/operations/errors and [ADR0042](docs/adr/0042-windows-owner-authentication.md) for the decision. This is a proposed contract/candidate; Moyai agreement, interoperability and normal rollout are separate gates. Do not apply it automatically to the installed configuration or delete existing keys, DBs or trust assets.

## PR source publication

`githubie pr publish-create --file <arguments.json>`

`githubie pr publish-status <repository> <operation-id>`

`github_pr_publish_create` requires an explicit route, fixed SHA, UUID and interactive approval. `github_pr_publish_status` reconciles the same UUID through reads. Check status before any later request after an unknown outcome, and inspect both effect states in failure data. Ordinary push permission is unchanged.

See the [contract](docs/specifications/pr-source-publication.md) for input, capabilities, authorization and recovery.

`githubie repo settings get <repository>` and `githubie repo settings update --file <arguments.json>` use the existing current-user host. The file contains `{repository, changes}`. The same commands work through `githubiemcp`. Publication-list updates use `repository.settings.write` and existing Desktop approval; missing fields preserve, `[]` disables publication, null rejects. No list is inferred from routes or legacy commit values.
