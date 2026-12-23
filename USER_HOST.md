# User host (2.0)

[English](USER_HOST.md) | [日本語](USER_HOST.ja.md)

`<install-root>` means the actual user-selected installation directory (default `C:\Githubie`). The sole configuration is `config\githubie.json` under the parent of the running executable's `bin` directory.

Githubie 2.0 runs the HTTP host and tray in one signed-in user's process. Machine binaries stay in `<install-root>\bin`; configuration is shared only through `<install-root>\config\githubie.json`; repository databases, credentials and logs belong to that user's profile. A matching 1.x MSI and the preserved machine data provide recovery to the old Service model.

## Install and upgrade

Run the versioned package's coordinator from a **non-elevated** PowerShell window as the intended user:

```powershell
.\Install-UserHost.ps1 -MsiPath .\Githubie-2.1.0.0-win-x64.msi -InstallRoot "D:\Apps With Spaces\Githubie"
```

Only MSI execution requests UAC elevation. Another administrator may approve UAC; user setup resumes under the original SID and Windows session. Setup applies user_host.autostart_enabled from the canonical JSON (default ON for a new canonical file) and reads the current user entry back. Upgrade/repair preserves a stored false value in that same JSON. A rejected UAC prompt, MSI failure, incorrect installed version, user-context change or failed startup readback reports incomplete setup. MSI binary installation alone is not complete user setup; a fresh MSI requires the coordinator's pending-user-setup properties.

If the CLI's initial startup wait does not confirm readiness, the coordinator checks the current user's host control response for up to 60 additional seconds. Setup remains incomplete if readiness is still unconfirmed. A timeout does not establish that the host has stopped; check `githubie host status` and logs before retrying.

For managed deployment, the administrator may stage MSI binaries with `GITHUBIE_USER_SETUP_PENDING=1 GITHUBIE_TARGET_SID=<intended SID>`. Finish the same deployment by running `Install-UserHost.ps1 -UserSetupOnly -Quiet` in that intended non-elevated user's session. Session 0/System installation cannot register another user's logon task. Do not mark a managed installation complete until the user phase succeeds. `-Quiet` does not start the current host; the sign-in entry is still registered and verified.

Upgrade removes the legacy `Githubie` Windows Service. It preserves the legacy `<install-root>\config`, `data`, encrypted token files and logs. **The canonical JSON is shared; a fresh user profile does not import the old machine database or token blobs.** Re-register repositories and re-enter tokens through the dedicated UI. Do not copy the old shared database or machine-scope DPAPI blobs into a user profile.

`-InstallRoot` selects the installation directory. When omitted, upgrades retain the recorded directory; fresh installs default to `C:\Githubie`. When upgrading an older package that did not record a custom directory, supply that directory explicitly. MSI accepts `INSTALLROOT` and records the actual directory in HKLM. User setup reads the 64-bit registry location to launch the installed CLI and rejects a mismatch with an explicit directory. `-UserSetupOnly` uses the same recorded location.

## Profile and host operations

The profile root is the Windows LocalApplicationData known folder plus `Akatsukisoft\Githubie` (normally `%LOCALAPPDATA%\Akatsukisoft\Githubie`).

| Item | Location / behavior |
| --- | --- |
| Identity | `profile.json`: schema, profile UUID and owner SID |
| Host settings | `<install-root>\config\githubie.json`: `user_host.moyai_integration`, `user_host.direct_unrestricted` |
| HTTP settings | The same canonical JSON: `mcp_port`, `mcp_path`, optional Provider trust |
| Startup preference | The same canonical JSON: `user_host.autostart_enabled` (default true); applied to the current user's logon task |
| Repositories and protected tokens | `data\githubie.db`, single SQLite transaction for registration |
| Connection discovery | `data\connection.json`, schema 1 metadata and a protected credential, rotated each host start and removed when the host stops |
| Logs / startup record | `logs`, `data\host-state.json`: the startup result (`initializing`, `ready` or `failed`) of the most recently started host process with its PID and process name. A stop does not rewrite it, so `ready` can remain after the host stops. It is not a liveness signal: decide whether the host is running from `data\connection.json` and `githubie host status`. |

Every profile uses the canonical JSON's configured loopback port. Binding a port later owned by another process fails closed; it never adopts that listener. One profile can be hosted by one Windows session at a time. Another session must wait for the owning host to stop/log off. Discovery checks SID, profile, session, PID and process start time.

```powershell
githubie profile status
githubie host start
githubie host status
githubie host endpoint
githubie autostart off
githubie autostart on
githubie host restart
githubie host stop
githubie logs
```

Startup toggles affect the next sign-in and persist independently of the current host's lifetime. Stopping/restarting does not change the preference. A stale sign-in entry is reconciled with the saved preference before starting business services. The tray offers the same startup toggle and restart. Logoff cancels the host and owned dialogs, with a bounded shutdown.

Startup uses the task `Githubie.UserHost-<user SID>` in the Task Scheduler root folder. It runs at the current user's logon with normal privileges and does not depend on Explorer. The HKCU `Run` value `Githubie.UserHost` from 2.2.7.0 and earlier is moved to the task during user setup, the next automatic start or an ON/OFF change, and is deleted only after the task has been read back. Disabling the task in Task Scheduler counts as startup OFF. Before returning to 2.2.7.0 or earlier, run `githubie autostart off` to avoid a double start.

### Tray Server menu

Right-click the white H icon in the Windows notification area and open **Server**. **Status** shows a green LED when the HTTP server is ready and a gray LED while off. **Start** is disabled while starting or running. **Stop** is disabled while stopped; both commands are disabled during shutdown.

**Server > Stop** stops HTTP and revokes its connection information while keeping the tray available. Choose **Server > Start** to start it again. While stopped, HTTP clients and CLI host control are unavailable; use this tray's Start or Exit command rather than launching another host process. **Exit Githubie** closes the whole application. The existing CLI stop/restart commands continue to end the process when the server is running. See [ADR 0051](docs/adr/0051-tray-server-lifecycle.md).

The tray icon itself shows the same state as a round lamp at its bottom-right corner, in the colors used by Itoguruma, Moyai and Kotodama:

| Server state | Lamp | Tooltip |
|---|---|---|
| Running (HTTP ready) | Green | Githubie - Server running |
| Starting | Gray | Githubie - Server starting |
| Stopping | Gray | Githubie - Server stopping |
| Stopped | Gray | Githubie - Server stopped |

The lamp changes as soon as the state changes; there is no periodic check. See [ADR 0054](docs/adr/0054-tray-icon-status-lamp.md).

## Codex and Claude Code

Use the stdio bridge; it reads the current user's protected discovery and adds the HTTP credential internally. No PAT or session credential is written to client settings or stdout.

```powershell
githubie configure codex
githubie configure claude
# Explicitly replace only the documented credential-free 1.x loopback entry:
githubie configure codex --replace-legacy
githubie unconfigure codex
githubie unconfigure claude
```

Configuration is user scoped: Codex `config.toml` under its configuration home (`CODEX_HOME` when set), and Claude Code's user `~/.claude.json` `mcpServers` object. The registered command is the installed `githubie.exe` with `mcp stdio`. Existing unrelated settings and other MCP servers are preserved. Matching owned entries are idempotent; foreign entries, malformed files, secret-bearing legacy transport entries and observed concurrent edits are preserved with an error. The writer validates TOML/JSON and stages a complete replacement before atomic publication. Close other configuration writers while changing registration.

Restart/reconnect the AI client after registration. Project or managed settings may override user settings; Githubie does not alter those scopes. `unconfigure` removes only this installation's matching command/arguments. If the AI client is absent and has no user configuration, configure reports an error without creating its settings.

The bridge preserves JSON-RPC IDs, notifications, SSE responses and cancellation. Killing/closing the bridge cancels its outstanding HTTP calls; it does not stop the host. Mutations are never automatically retried after a transport failure. Inspect the operation's state before retrying.

See the official [Codex MCP documentation](https://learn.chatgpt.com/docs/extend/mcp?surface=cli) and [Claude Code MCP documentation](https://code.claude.com/docs/en/mcp) for client scope and precedence.

## Repository registration and credentials

Invoke `github_repository_register` through MCP or `githubie mcp call github_repository_register '<JSON arguments>'`. Consent and token screens launch in the host's own user/session; they do not select another active desktop. The consent screen comes to the front, but for the first 1.5 seconds its **Approve** and **Deny** buttons are disabled and Esc, Enter, Space and closing the window are ignored, so keys typed into another application cannot decide the request. Initial focus is on the details box, not on a button. Token input uses the dedicated UI. An explicit **Register without token** action creates a local-only registration. Cancel/close, rejected consent, launch/protocol/timeout failure, encryption failure or persistence failure leaves no new registration. Settings and encrypted token commit together; duplicate IDs do not overwrite existing data. Rename/unregister update the user database and credential IDs in one transaction.

`githubie auth set <repository>` opens the host's token UI. Cancel or save failure preserves an existing token. `auth delete` and `auth test` also go through the host; the CLI does not open the repository database. Keep tokens out of command arguments, JSON and logs. The old `--console` token path is a 1.x feature, not a 2.0 user-host input method.

GitHub repository creation involves an external API and cannot be a local SQLite transaction. If GitHub creation succeeds but local linking/registration fails, the result identifies the created repository. Inspect that result and remote state; do not blindly retry or delete a remote repository as an implicit rollback.

## HTTP, IPC and Moyai

Loopback is not user authentication. Every user-host HTTP request, including bootstrap, requires the random per-start `X-Githubie-Session` credential, `X-Githubie-Generation` and valid Host/Origin. Credentials are protected with CurrentUser DPAPI and private profile ACLs; legacy machine-format blobs are not imported. The same-user control pipe additionally checks the kernel-reported client Windows session and per-start credential.

Moyai mode is enabled by `user_host.moyai_integration` in `<install-root>\config\githubie.json` and requires the existing `provider_authentication` issuer/trust/replay/project settings in `githubie.json`. ES256 assertion validation, replay protection, operation binding and the selected direct-access policy remain enforced after owner authentication. A valid owner credential does not replace an assertion. A Bearer assertion does not replace the owner credential.

A user-session Moyai client must attach the matching user's owner credential and generation to all HTTP requests, and additionally its signed assertion for protected Provider operations. The old shared LocalSystem client's access is not silently inherited. Rebind the endpoint/trust/project mappings for the fresh profile and validate the consumer before switching normal workflows. Do not add a protected connection credential to a shared machine configuration or print it via a helper.

### Versioned discovery contract (candidate, Consumer agreement pending)

Resolve only the selected current user's default profile under LocalApplicationData/Akatsukisoft/Githubie. Never scan ports, choose another profile or fall back to the old Service or unversioned `connection.dpapi`. The user-host endpoint is restricted to `http://127.0.0.1:<port>/mcp` without userinfo, query or fragment. The port comes only from the canonical JSON and is not reselected on restart.

The UTF-8 JSON record has exactly these 13 snake_case fields: `schema_version` (1), `provider_id` (`githubie`), `profile_id` (GUID), `owner_sid`, `session_id` (Int32), `process_id` (Int32), `process_start_utc_ticks` (.NET UTC ticks, Int64), `endpoint`, `generation` (32-character GUID N), `runtime_path` (absolute executable path), `runtime_sha256`, `profile_sha256`, and `protected_credential`. SHA-256 values are uppercase hex of the selected executable and the exact `profile.json` bytes. Consumers pin the selected executable path/hash and profile; hashes are not signatures or permission to select an arbitrary runtime.

`protected_credential` is standard padded Base64 of: UTF-8 `Githubie.UserDPAPI.v2` + NUL + a Windows DPAPI CurrentUser blob. Additional entropy is UTF-8 `Githubie/UserHost/Connection/v1`; the DPAPI plaintext is the UTF-8 standard padded Base64 string of 32 random credential bytes. The header carries that plaintext string, not the encrypted blob. Plaintext exists only in memory. The record's string representation and discovery errors omit credentials and protected content.

Before decrypting, reject duplicate/unknown/missing fields, records over 65536 bytes, unsupported schema/Provider, reparse points in the path, and broadened/non-owner ACLs. Root/data ACLs must disable inheritance and allow only the current owner SID; profile/discovery files may inherit only that owner. Verify the current SID/profile/session, live PID and exact start ticks, selected executable path/hash, and exact profile hash on each discovery read. Publish by a same-directory temporary file and atomic replacement. Rotate generation and credential each start. A previous generation cannot delete its successor's discovery on shutdown.

Stable local error codes: `discovery_missing`, `discovery_invalid`, `discovery_unsupported`, `discovery_profile_mismatch`, `discovery_acl_rejected`, `discovery_reparse_rejected`, `discovery_host_stale`, `discovery_runtime_mismatch`, `discovery_runtime_unavailable`, `discovery_credential_invalid`, `discovery_endpoint_rejected`. Owner/generation HTTP rejection is 403 with `X-Githubie-Error: user_host_owner_rejected`. ES256 errors retain their separate existing authentication contract.

The native client disables redirects and re-resolves discovery at most once after that explicit owner rejection, only for initialize/ping/tools-list/prompts-list/get-version metadata and before any response frame. It never automatically retries a mutation or transport failure with an unknown outcome. Other Consumers must preserve the same bound and reconcile state before resending a mutation. This candidate does not establish Moyai interoperability or authorize live installation; the previous 706-test/MSI evidence describes the earlier source.

## Uninstall and recovery

Before removing binaries, run `unconfigure` for the AI clients you configured, stop the user host and set autostart OFF. Remove the installed MSI with administrator approval. User and legacy data are retained; other users' profiles are not modified.

To recover the previous Service deployment, stop the new user host, disable its sign-in startup, remove the 2.0 MSI, then install the saved matching 1.x MSI with its previous Moyai/direct-mode choices. Verify the restored version, Service readiness and old data before reconnecting clients. Never copy new CurrentUser credentials back into machine storage. Retain the user profile separately for a later retry.

## Acceptance

Deployment acceptance includes fresh install, upgrade/repair preserving OFF, alternate-administrator UAC, cancellation/failure, user-phase completion readback, uninstall/reinstall/recovery, sign-in/logoff, tray actions and same-session dialogs. Verify consent/token success, skip, cancel, launch/timeout/protocol failure, transaction rollback and existing registration preservation. Test unauthorized HTTP/IPC, port/session conflicts, credential rotation, and representative read/write/error behavior with both Codex and Claude Code plus the intended Moyai consumer. Building an MSI does not by itself establish those live results.

## Single operational configuration (2.1.0.0)

Only `<install-root>\config\githubie.json` is read and written. The `user_host` object contains `moyai_integration` (false), `direct_unrestricted` (false) and `autostart_enabled` (true); parentheses show omitted-field defaults. `direct_unrestricted=true` requires `moyai_integration=true`. Legacy mode flags may only repeat enabled JSON values. Old per-profile `githubie.json`, `host.json` and `startup.json` are ignored and never recreated or automatically merged.

The shared startup preference applies to the current user's logon task (`Githubie.UserHost-<user SID>` in Task Scheduler) during setup/logon. Toggling it requires write permission to the canonical file and preserves other JSON settings; write/readback failure restores the previous task. Other users apply the preference on their next setup/logon. MSI installs default JSON only when absent and preserves existing settings on upgrade/uninstall. Inspect the canonical file before cutover: old 1.x readers do not understand the new `user_host` property. Do not overwrite an existing operational file with the example. See [ADR0041](docs/adr/0041-single-canonical-configuration.md) and [ADR0055](docs/adr/0055-logon-task-autostart.md). Profile identity, connection and database files are runtime data, not alternate configuration.

## Windows owner authentication (candidate 2.1.0.0)

Explicitly set `user_host.authentication_mode=windows_owner` in the sole JSON to trust Moyai/native callers authenticated as the same Windows owner. Omission selects `legacy` and preserves previous behavior. Fresh MSI default JSON explicitly selects `windows_owner`; existing JSON is never overwritten. This mode requires `--user-host` and is rejected by the legacy Service.

Every HTTP request requires schema1 discovery's `X-Githubie-Session` and `X-Githubie-Generation`. ES256 assertions, Issuer keys, Project signature scopes and legacy tokens are not required. Old Moyai/direct settings and trust assets are preserved but not used for authorization in this mode. Repository/branch policy, owner approval, external-service credentials and audit remain. The audit actor is the Windows owner SID.

Consumers verify the Provider version and explicit `github_provider_capabilities.authentication.owner_authentication` contract and target tool name before dispatch. Ordinary capability flags alone do not establish signature-free support. An Authorization header in owner mode returns403/`user_host_auth_mode_mismatch`; owner/generation rejection retains403/`user_host_owner_rejected`. No alternate-mode fallback or automatic unknown-outcome mutation replay is allowed.

See [Windows owner authentication v1](docs/specifications/windows-owner-authentication-v1.md) for exact fields/operations/errors and [ADR0042](docs/adr/0042-windows-owner-authentication.md) for the decision. This is a proposed contract/candidate; Moyai agreement, interoperability and normal rollout are separate gates. Do not apply it automatically to the installed configuration or delete existing keys, DBs or trust assets.
