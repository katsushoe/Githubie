# Release Process

[English](RELEASE.md) | [日本語](RELEASE.ja.md)

## 2.2.8.0

- Sign-in startup now uses a per-user Task Scheduler logon task, `Githubie.UserHost-<user SID>`, instead of the HKCU `Run` entry. Explorer processes `Run` entries, so the tray did not start when Explorer crashed during sign-in.
  - The task runs with the user's normal privileges and needs no elevation to register. It has no execution time limit and also starts on battery.
  - The old entry is moved automatically during user setup, the next automatic start or an ON/OFF change. It is deleted only after the task has been read back. The saved ON/OFF choice is unchanged.
  - Before returning to 2.2.7.0 or earlier, run `githubie autostart off` to avoid a double start.
- This MSI is unsigned. Startup auto-update does not apply it; install the MSI manually to update.
- Validation: 1,196 automated tests; all passed except one integration test that uses real git, which passed when rerun by itself. This change does not touch git operations. On Windows, an upgrade from 2.2.7.0 moved the old entry to the task and kept the configuration unchanged, and the host started from the task. After signing out and in again, the host started from the task two seconds after sign-in.

## 2.2.7.0

- Added `github_repository_topics_get` and `github_repository_topics_update` for repository topics, the labels in the GitHub About section (requested by Cupper, CR-2026-12-16-repository-topics).
  - `github_repository_topics_get(repository)` returns `{owner, repo, topics[]}`.
  - `github_repository_topics_update(repository, topics[])` replaces all topics with the array, as GitHub's `PUT /repos/{owner}/{repo}/topics` does. An empty array removes all topics. The response has the same shape and holds the topics GitHub stored.
  - Each topic must be 1–50 lowercase letters, digits or hyphens, starting with a letter or digit, with at most 20 topics and no duplicates. Invalid input returns `repository_topics_invalid` (`not_executed`) without calling GitHub, and the diagnostic names the index of the first invalid topic.
  - The update uses the same assertion scope as description update (`provider.githubie.repository.description.write`) and is recorded in the audit log in the same way. It does not ask for Desktop approval.
  - CLI: `githubie repo topics get <repository>` and `githubie repo topics update <repository> <topic>...`. To remove all topics, use `--clear` instead of topics.
  - `github_provider_capabilities` reports `repository_topics: true`.
- This MSI is unsigned. Startup auto-update does not apply it; install the MSI manually to update.
- Validation: 1,185 automated tests. Domain, Application, CLI and Server passed in full. In Infrastructure, a few real-Git integration tests failed in each full run, a different few each time, and each of them passed when run again on its own. This change does not touch Git operations.

## 2.2.6.4

- `github_provider_capabilities` now answers for a well-formed Repository ID that is not registered, so a consumer can check `repository_create` before calling `github_repository_create` (requested by Moyai, CR-2026-12-12-provider-capabilities-before-create). Previously it failed with `repository_not_found`, and the ID passed to `github_repository_create` is always unregistered.
  - The capabilities do not depend on the repository, so an unregistered ID returns the same host capabilities, including `authentication.owner_authentication`, as a registered one.
  - The new `repository_registered` field is `true` for a registered ID and `false` otherwise. Responses for registered IDs are otherwise unchanged.
  - A malformed ID that is not registered now fails with `invalid_repository_id` instead of `repository_not_found`.
- This MSI is unsigned. Startup auto-update does not apply it; install the MSI manually to update.
- Validation: all 1,161 automated tests passed.

## 2.2.6.3

- 2.2.6.2 was not released on its own. This release also contains the 2.2.6.2 changes below.
- The consent screen (`Githubie.ApprovalPrompt`) no longer reacts to keys typed into another application when it comes to the front. Previously it took the foreground with focus on **Deny** and Esc mapped to deny, so a keystroke meant for another window could deny a request about four seconds after it appeared, before the user saw it (reported by Moyai on 2026-12-10). For the first 1.5 seconds the **Approve** and **Deny** buttons are disabled and Esc, Enter, Space and closing the window are ignored. Initial focus is on the details box instead of a button. Denying remains the safe side; no request could be approved by mistake.
- `githubie host start` and `githubie host restart` no longer hang a caller that captures their output, such as a PowerShell variable assignment or a CI step. The host process inherited the caller's handles, including its output pipe, so the caller kept waiting after the command printed `ready` or `restarted`. The host is now started without inheriting the caller's handles.
- This MSI is unsigned. Startup auto-update does not apply it; install the MSI manually to update.
- Validation: all 1,157 automated tests passed.

## 2.2.6.2

- Fixed `githubie mcp stdio` failing after the user host restarts. The bridge kept the connection it read at startup. After a restart the host rejects that old credential and generation. Metadata requests such as `get_version` re-read the connection for each request and succeeded, but every other tool call (fetch, status, commit, push, pull request creation and so on) kept failing with `User host request failed. Inspect state before retrying a mutation.` until the MCP client was reconnected.
  - When the host rejects the owner credential, the bridge now reads the connection again and keeps the new one for all later requests.
  - A rejected tool call is not resent automatically. The host rejects it before running it, so the bridge reports that the request was not executed and can be sent again. Metadata requests are still resent once.
- `USER_HOST.md` now states that `data\host-state.json` records the most recent startup and can still show `ready` after the host stops. Use `data\connection.json` and `githubie host status` to tell whether the host is running.
- This MSI is unsigned. Startup auto-update does not apply it; install the MSI manually to update.
- Validation: all 1,151 automated tests passed.

## 2.2.6.1

- Fixed GitHub branch protection defects found during Moyai's real-GitHub acceptance.
  - GitHub omits disabled status-check, PR-review and push-restriction sections from its responses. Githubie treated them as missing, so a rule it had created was read by `github_branch_protection_get` as `policy: null` and `can_update: false`, and create or update results were reported as `branch_protection_result_unknown`. A missing section is now read as disabled.
  - `github_branch_protection_delete` can now remove a rule that cannot be normalized. The approval prompt shows GitHub's rule with URL fields removed. Removal does not need to preserve existing settings.
  - When required fields are missing for a new rule, Githubie does not fill in defaults. It returns `branch_protection_invalid_input` (`not_executed`) and lists the missing argument names, such as `require_pull_request`, in the diagnostic. Previously the error was `branch_protection_unsupported_policy` without a reason.
- This MSI is unsigned. Startup auto-update does not apply it; install the MSI manually to update.
- Validation: all 1,148 automated tests passed.

## 2.2.6.0

- The tray icon shows the server state as a round lamp at its bottom-right corner: green while the HTTP server is running and gray while it is stopped, starting or stopping. The colors match Itoguruma, Moyai and Kotodama, and the Server > Status LED now uses the same green and gray. The tooltip shows the state, for example `Githubie - Server running`. See ADR 0054.
- This MSI is unsigned. Startup auto-update does not apply it; install the MSI manually to update.
- Validation: all 1,140 automated tests passed.

## 2.2.5.1

- `github_tag_delete` can delete GitHub placeholder tags (`untagged-` followed by 20 lowercase hex digits) that GitHub created when it replaced a draft release's tag. Tags matching `tag_pattern` are handled as before. A placeholder tag used by a published release is rejected with `tag_in_use_by_release`. Tag creation rules are unchanged. See ADR 0053.
- This MSI is unsigned. Startup auto-update does not apply it; install the MSI manually to update.
- Validation: all 1,128 automated tests passed.

## 2.2.5.0

- `githubie mcp stdio` and `githubiemcp stdio` now read standard input as UTF-8. On Japanese Windows they previously decoded it with the console input code page (932), so arguments containing non-ASCII text (release bodies, pull request bodies and comments, commit messages, selected-commit patches and so on) corrupted the JSON, ended the bridge and surfaced as `Connection closed`. Lines that cannot be parsed and malformed requests now receive a JSON-RPC error and the bridge keeps running.
- Adds `tag_name` to `github_release_update` to reattach an existing release to an existing tag. The tag must satisfy the tag policy and exist on GitHub.
- PATCHing a draft release without `tag_name` can make GitHub replace its tag with `untagged-…` and create that tag on the default branch when published. Release creation, publication and updates now always send the tag, retag a newly created draft whose tag differs, and return `release_tag_mismatch` when GitHub still reports another tag.
- `github_release_create` retries find an existing draft through the release list instead of creating a duplicate, and `github_release_asset_upload` refreshes the release by ID so drafts work.
- `scripts\Build-Msi.ps1` removes the WiX intermediate directory and builds the installer without incremental reuse. It previously could ship an MSI linked by an earlier build (with an older version or payload). The script now also fails if the MSI was not written by the current run or its ProductName/ProductVersion differ from the requested values.
- This MSI is unsigned. Startup auto-update does not apply it; install the MSI manually to update.
- Validation: all 1,111 automated tests passed.

## 2.2.4.1

- Shows the running Githubie version at the top of the tray menu.
- This MSI is unsigned. Startup auto-update does not apply it; install the MSI manually to update.
- Validation: all 1,095 automated tests passed.

## 2.2.4.0

- Adds the white H icon with a bold black outline and Git-style nodes to the tray, application executables, dialogs and installed-app listing.
- Adds Server > Status / Start / Stop. The LED is green only after HTTP readiness and dark gray while off. Stopping the server keeps the tray available for starting it again; Exit Githubie ends the application.
- Renames the full restart command to **Restart tray and MCP server**.
- Retries a short-lived Windows access denial when publishing server readiness while a reader has the state file open.
- Validation: all 1,095 automated tests passed, including the Windows readiness file replacement regression test.

## 2.2.3.0

- This release ships an unsigned MSI. Install it manually to upgrade, since startup updates require a valid signature.
- `github_repository_merge` merges an explicitly specified local branch, remote-tracking branch, tag or commit into the checked-out branch without pushing. A conflict aborts without changing the working tree, index or HEAD and lists the conflicted paths; the merge is committed only when every conflicted path has an explicit resolution.

## 2.2.2.0

- This release ships an unsigned MSI. Install it manually to upgrade, since startup updates require a valid signature.
- `githubie repo relocate <repository> <local-root>` changes a registered local root after interactive Desktop approval. Junctions and symbolic links are rejected.
- Git AskPass reads the tokens stored by the user host, so push and other authenticated Git operations work through the user host.
- The user host no longer opens a console window when it starts at Windows sign-in.

## 2.2.1.0

- This release ships an unsigned MSI. Install it manually to upgrade, since startup updates require a valid signature.
- **About Githubie…** in the Windows notification area shows the product name, description, running version, and publisher.
- The interactive host runs in the Windows notification area. **Settings…** controls sign-in startup and startup updates. Automatic installation requires a newer stable MSI with a valid Akatsukisoft signature.
- Settings are stored in `<install-root>\config\githubie.json`. An in-place upgrade from 2.2.0.0 preserved the configuration, user profile, registered repositories, and sign-in startup setting on Windows.

## 2.0 user host

Use the [canonical user-host guide](USER_HOST.md) for 2.0 installation, paths, CLI/MCP registration, startup, security, uninstall and recovery. Binaries stay in `C:\Githubie`; mutable data is per user. Old Service settings/tokens are not imported: re-register repositories and credentials. `configure codex|claude` registers a credential-free stdio command.

## 1.x reference and recovery

The following Service paths, direct token input and installation procedures describe 1.x. The 2.0 guide above takes precedence. Unchanged typed MCP tool argument/result schemas still apply to 2.0. Historical acceptance statements apply only to their stated versions.

Version `1.8.13.2` corrects ordinary/selected local commits to target only the current attached branch independently of PR routes, push allowlists and branch protection. It adds branch/SHA result fields, atomic expected-branch/HEAD verification, private-index preservation and legacy JSON compatibility. Push/merge/history authorization is unchanged. See ADR 0039. This entry describes the candidate; installation, live Moyai acceptance and public release are separate checkpoints.

## Versioning

Githubie uses four-part display versions: `major.minor.patch.revision`. MSI comparison uses the first three parts and permits same-three-part upgrades so revision-only releases can replace an installed build. Display version `1.8.11.0` is installed locally but has not been published.

Version `1.8.11.0` adds per-repository pull request route allowlists. Routes can be read and updated through approved Repository Settings, and `github_pr_create` accepts explicit source and destination branches. Omitting both keeps each repository's legacy configured DevelopBranch-to-MainBranch route; disallowed routes are rejected before the GitHub API call. The Repository Settings read/partial-update feature is also included. All 577 tests passed, and the WiX MSI built with 0 warnings and 0 errors. MSI: `.local/installer/output/Githubie-1.8.11.0-win-x64.msi`; SHA-256: `EE934F2B3A1A4987C6E4C1197F95903224FA2D975172F69EA43B5069480B9304`. On 2026-10-15 it was upgraded into `C:\Githubie`; the Windows service is Running and the live MCP version reports 1.8.11.0. No GitHub Release, commit, or push was performed.

Version `1.8.10.0` adds path-selective stash push, list, apply, and drop through MCP and the generic CLI caller (ADR 0034). Push includes untracked files and accepts repository-relative paths; omitted paths select all changes. Apply restores the index, and apply/drop require a full stash object ID. The operations use the existing repository allowlist, assertion scopes, and audit path.

Version `1.8.9.9` corrects Git remote URL comparison to preserve the case of the owner/repository path as required by the Moyai Repository Provider Contract, while matching the host case-insensitively (ADR 0032). The change is committed on `develop` as `a9d1486`; all 513 automated tests passed. On 2026-10-01 it was installed at `C:\Githubie` from an administrator session (keeping `--moyai --direct-unrestricted`) and published as GitHub Release `v1.8.9.9` from main `10ded57` (PR #42) through Moyai, with the MSI, the ZIP, and their SHA-256 files. The MSI SHA-256 is `8314EA587698B1E575FC6173ABE648F65FE5ABA62F61AA7BC300735EF5E0CE09`.

Version `1.8.9.8` follows the Moyai Repository Provider Contract rule for Git remote resolution (ADR 0032). Git operations that contact the remote accept an optional `remote` argument and choose the remote from that argument, then the registered name, then the only HTTPS remote whose URL points to the registered repository (with several, `github-origin-https`). Named remotes are verified without fallback, failures use `provider_remote_not_found`, `provider_remote_ambiguous`, and `provider_remote_mismatch` (SSH keeps `remote_https_required` in `error.provider.code`), and `github_provider_capabilities` reports `remote_resolution` version 1, mode `repository_url`. All 510 automated tests passed. On Windows, the upgrade at `C:\Githubie` kept `--moyai --direct-unrestricted`; capabilities returned `remote_resolution`, status and fetch succeeded with the registered `origin` and with `remote=origin`, and `remote=no-such-remote` returned `provider_remote_not_found`. The MSI SHA-256 is `8F4C60D1DA39957D99A4D585B525154F1FD7DE77CA03028E2D4B79D2215996A3`. Version `1.8.9.8` was published on 2026-09-28 as GitHub Release `v1.8.9.8` from main `d97d6a5` (PR #40) through Moyai, with the MSI, the ZIP, and their SHA-256 files. With `direct_connection: unrestricted`, a native MCP client without `Authorization` then committed and pushed this record to `develop` directly.

Version `1.8.9.7` follows the Moyai Consumer Contract `direct_connection`: with `--moyai` alone, header-less loopback calls may use only `repository.read` tools, and `--moyai --direct-unrestricted` (MSI `DIRECT_UNRESTRICTED=1`, remembered) allows every repository tool. `github_provider_capabilities` reports `authentication.integration_mode` and `authentication.direct_connection`. A repository without a Moyai Project UUID (such as one created by `github_repository_create`) no longer stops the service in Moyai integration mode; Moyai requests for it are rejected and a warning is logged. The composition error is now kept in `service-state.json`. All 491 automated tests passed. On Windows, the first install attempt failed with the unmapped `kotodamaspecguard` and rolled back; after the fix, the install at `C:\Githubie` registered `--moyai --direct-unrestricted`, the service started with `integration_mode=moyai, direct_connection=unrestricted`, capabilities returned those values, a direct `github_fetch` succeeded, and an invalid assertion returned 401. The MSI SHA-256 is `5CA0AC3F183AFCD202592C1417197A6DE1583832D39B64B6812A490BF09F9B7B`.

Version `1.8.9.6` adds `github_repository_create`, which creates a GitHub repository after desktop approval (ADR 0031). With `local_root`, it sets an unconfigured `origin` to the new repository and registers it without repeating the approval or token prompt. All 478 automated tests passed. On Windows, the upgrade at `C:\Githubie` (keeping the `--moyai` integration mode) and real creation were verified. A token without permission returned `permission_denied` with GitHub's reason, created neither the repository nor `origin`, and removed the token saved by that call. A token with creation permission created the private repository `katsushoe/KotodamaSpecGuard`, set `origin`, and registered it as `kotodamaspecguard`. The MSI SHA-256 is `435F1E4F52B40A4001C9241F761C0D59FDF9D39CB670A3DF3353B154D547FD65`.

Version `1.8.9.5` returns GitHub REST API failures with the GitHub HTTP status and response `message` (plus `documentation_url` when present) in `error.diagnostic`, and writes the same diagnostic to the audit log under the same correlation ID. Credentials are never included, and diagnostics are limited to 500 characters. A merge that GitHub rejects with 405 while the pull request is reported mergeable now returns the non-retryable `pull_request_merge_rejected`. All 451 automated tests passed. On Windows, the upgrade at `C:\Githubie` (keeping the `--moyai` integration mode), MCP version 1.8.9.5, a diagnostic and matching audit correlation ID for a missing pull request, and the absence of tokens in the log were verified. The MSI SHA-256 is `1084CBAF07B70A82E8C2806CDFDCEB1E4364FC50B1A649B7260E58A5A6AD83C2`, and the ZIP SHA-256 is `3706670E0D7CFD2B1C401DBC73D927E9860BAC12AFCF5FF7E338AC0D60A71A80`.

Version `1.8.9.4` stores an optional commit author name and email per registered repository. `github_repository_commit` passes that identity explicitly to Git, uses valid repository-local settings for legacy registrations, and returns `author_identity_missing` before staging when neither source provides both values. All 441 automated tests passed. The MSI and ZIP were built locally with SHA-256 files. The MSI upgrade at `C:\Githubie`, installed version, automatic service startup, configuration check, and preservation of configuration and data were verified. Publication remains pending.

Version `1.8.9.3` introduces the following changes:

- Moyai Provider Assertion (ES256) validation now runs only in Moyai integration mode, entered with the `--moyai` server option; standalone mode is the default. The MSI selects integration mode with `MOYAI=1` and keeps that choice across upgrades.
- The five-minute token GUI timeout was removed. The GUI now waits until the token is entered, the prompt is cancelled, or the dialog process exits.
- MSI and ZIP builds now publish each project separately and verify the assembly versions the server requires, such as `System.Text.Json`.

All 433 automated tests passed. The MSI and ZIP builds and their SHA-256 values were verified. On Windows, the standalone upgrade at `C:\Githubie`, the installed version, the service start, configuration validation, and direct repository tools were also verified.

Version `1.8.8.3` force-syncs the exact local tag ref after a remote tag is replaced, preventing a stale local tag from producing a false non-fast-forward failure. All 371 automated tests passed, and the MSI upgrade was verified at `C:\Githubie`.

Version `1.8.8.1` makes `github_tag_create` persist the same tag object as the remote annotated tag in the local tag ref of the same registered repository. Persistence failures no longer return success, and `github_tag_push` succeeds idempotently when the remote tag already matches.

Version `1.8.8.1` was verified on Windows with all 366 automated tests passing, MSI build and SHA-256 generation, upgrade installation to `C:\Githubie`, installed version, automatic Windows Service startup, configuration validation, and preservation of nine registered projects.

Version `1.8.8.0` adds the Moyai-compatible GitHub Release create, get, publish, and withdraw lifecycle. A version maps to `v{version}`; withdrawal deletes the Release while retaining its tag. All 361 automated tests passed.

## Tags

Create annotated tags in the form `v<display-version>` on the configured `main` branch HEAD.

## Procedure

1. Confirm a clean `develop` branch and passing tests.
2. Update version references and release notes.
3. Build the MSI and ZIP with the scripts documented in [Package layout](PACKAGES.md).
4. Verify filenames, versions, SHA-256 files, package layout, and bundled documentation.
5. Validate MSI install, major upgrade, and uninstall on Windows.
6. Merge through the configured `develop` to `main` pull-request route.
7. Create the tag and GitHub Release, then attach the MSI, ZIP, and SHA-256 files.

## Validation Record

Phase 1 core implementation, Windows execution, live GitHub read/write operations, Windows Service operation, 114 automated tests, and MSI install/upgrade/uninstall were validated for version `1.0.0.0`. ADR 0013 records the MSI directory ACL correction found during that validation.

Version `1.1.0.0` adds the interactively approved, atomic, force-with-lease history rewrite tool and its dedicated approval prompt executable. ADR 0014 records its safety and recovery model.

Version `1.3.0.0` adds out-of-band approved MCP repository registration with GitHub identity derived from the local remote. ADR 0016 records the registration model.

Version `1.3.1.0` fixes MCP tool activation after repository registration support was added by registering the repository registration service in the HTTP host dependency injection container.

Version `1.3.2.0` normalizes Windows repository paths for Git `safe.directory`, allowing approved registration of repositories owned by another Windows account.

Version `1.3.3.0` adds real-Git registration regression tests and secret-free audit logging for repository registration results.

Version `1.3.4.0` routes registered GitHub SSH remotes through HTTPS for PAT-authenticated network operations without changing repository configuration.

Version `1.3.7.0` adds pull-request close/reopen operations and pull-request conversation comment listing/creation through the official GitHub REST API.

Version `1.3.8.0` adds pull-request approval and change-request review submission through the official GitHub REST API.

Version `1.3.9.0` requires HTTPS GitHub remotes so repository configuration matches PAT-authenticated Git transport.

Version `1.3.10.0` adds generic CLI access to every MCP tool through the running server, preserving the same policies, approvals, and audit path.

Version `1.4.0.0` adds retry-safe GitHub Release inspection, update, and asset upload/replacement, expands approved distribution asset types, and adds policy-validated tag deletion.

Version `1.5.0.0` adds repository Description operations, policy-restricted GitHub Actions workflow dispatch and run inspection, and standard-user audit-log ACL support with non-fatal logger failures.

Version `1.6.0.0` adds Server Instructions and the `githubie_usage` MCP prompt so agents receive Githubie's purpose, recommended workflow, and safety constraints from the server. It also allows the first push to create an absent remote branch after existing repository, remote, working-tree, and branch-policy checks pass.

Version `1.6.0.1` aligns pull-request mergeability with the shared retry contract, distinguishes calculating, mergeable, conflicting, blocked, and temporarily unknown states, and adds bounded pre-merge polling.

Version `1.6.0.2` persists repository registrations in SQLite with one-time JSON migration, targets approval prompts to active console or Remote Desktop sessions, and reports malformed prompt responses as unavailable instead of denied.

Version `1.6.0.4` aligns repository IDs with the Itoguruma Project Inbox ID rule, normalizes registration and rename inputs to invariant lowercase, and makes repository lookup case-insensitive across Git, GitHub, AskPass, and token access.

Version `1.6.0.4` passed all 285 automated tests. Its MSI install and upgrade at `C:\Githubie`, preservation of existing configuration and repository data, Windows Service startup, MCP response, and case-insensitive authenticated repository lookup were validated on a Windows machine.

Version `1.6.0.5` improves explicit local tag push diagnostics, distinguishes matching and conflicting remote tags, refuses conflicting remote tag overwrites, and documents that `github_tag_create` publishes a remote annotated tag without creating a local tag.

Version `1.6.0.5` passed all 291 automated tests. Its MSI and Portable ZIP builds and SHA-256 manifests, MSI upgrade at `C:\Githubie`, installed file version, preservation of existing configuration and repository data, Windows Service startup, CLI configuration check, and MCP response were validated on a Windows machine.

Version `1.6.0.6` adds policy-controlled repository working-tree diff and local commit operations, with standard response/error contracts, audit logging, and provider capability reporting.

Version `1.6.0.6` passed all 292 automated tests. Its MSI build and SHA-256 manifest, MSI upgrade at `C:\Githubie`, installed file version, preservation of existing configuration and repository data, Windows Service startup, CLI configuration check, and repository diff/commit MCP schemas were validated on a Windows machine.

Version `1.7.0.0` adds `list_projects` for discovering registered repository IDs, instructs agents to verify the selected project before every push, and returns registered candidates when a push targets an unregistered project.

Version `1.7.0.0` passed all 294 automated tests. Its MSI build and SHA-256 manifest, MSI upgrade at `C:\Githubie`, installed file version, preservation of existing configuration and repository data, Windows Service startup, CLI configuration check, `list_projects` response, and unregistered-push `error.candidates` were validated on a Windows machine.

Version `1.8.0.0` adds optional foreground token setup after repository registration approval, while keeping registration successful when token entry is skipped or storage fails.

Version `1.8.0.0` passed all 296 automated tests. Its MSI build and SHA-256 manifest, MSI upgrade at `C:\Githubie`, installed file version, preservation of existing configuration and repository data, Windows Service startup, CLI configuration check, MCP response, and repository-registration `token_configured`/`token_status` output schema were validated on a Windows machine.

Version `1.8.1.0` extends CLI `tools/call` requests to eleven minutes while retaining five-second status and discovery timeouts, allowing sequential approval and token prompts to complete without client cancellation. All 299 automated tests passed. Its MSI build and SHA-256 manifest, upgrade at `C:\Githubie`, installed file version, automatic Windows Service startup, CLI configuration check, MCP version response, and preservation of registered projects were validated on a Windows machine.

Version `1.8.3.0` also resolves and shows the registered repository URL when `githubie auth set` opens the token dialog. All 301 automated tests passed. Its MSI and portable ZIP builds and SHA-256 manifests, installation at `C:\Githubie`, installed version, automatic Windows Service startup, configuration check, and preservation of registered projects were validated on a Windows machine.

Version `1.8.3.1` records successful live-PAT HTTPS pull and tag-push verification. All 301 automated tests passed. Its MSI build and SHA-256 manifest, same-three-part upgrade at `C:\Githubie`, installed and MCP versions, automatic Windows Service startup, configuration check, preservation of nine registered projects, and manual uninstall/reinstall lifecycle were validated on a Windows machine. Manual uninstall removed the service and process while retaining configuration, database, and secret directories; reinstall recreated and started the service.

Version `1.8.3.2` records the confirmed MSI service-removal lifecycle and the conclusion that no WiX service-control change is required. All 301 automated tests passed. Its MSI build and SHA-256 manifest, same-three-part upgrade at `C:\Githubie`, installed and MCP versions, automatic Windows Service startup, configuration check, and preservation of nine registered projects were validated on a Windows machine.

Version `1.8.4.0` adds read-only GitHub Issue list/get operations to MCP and CLI. All 305 automated tests passed. Its MSI build and SHA-256 manifest, upgrade at `C:\Githubie`, installed and MCP versions, automatic Windows Service startup, configuration check, preservation of nine registered projects, and both Issue tools were validated on a Windows machine.

Version `1.8.5.0` supports repository status and the initial local commit before a repository has its first commit. All 307 automated tests passed. Its MSI build and SHA-256 manifest, upgrade at `C:\Githubie`, installed and MCP versions, automatic Windows Service startup, configuration check, preservation of nine registered projects, and unborn-branch status output were validated on a Windows machine.
