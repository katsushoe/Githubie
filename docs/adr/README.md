# Architecture Decision Records

| ADR | Decision |
| --- | --- |
| [0001](0001-fixed-git-command-gateway.md) | Fixed Git command gateway — one typed method per allowed operation, no arbitrary shell/args |
| [0002](0002-git-askpass-fixed-username.md) | `GIT_ASKPASS` helper with a fixed `x-access-token` username convention |
| [0003](0003-fixed-github-repository-gateway.md) | Fixed GitHub repository gateway — Allowlist resolves owner/repo, PR route is fixed |
| [0004](0004-dpapi-acl-secret-storage.md) | DPAPI (LocalMachine) token storage with ACL-restricted secrets directory |
| [0005](0005-local-streamable-http-mcp-server.md) | Local Streamable HTTP MCP server (initially 15 typed tools) |
| [0006](0006-common-mcp-tool-result.md) | Common `{ ok, operation, repository, data, error }` MCP tool result |
| [0007](0007-structured-audit-log.md) | Structured audit log with ASP.NET Core framework noise filtered out |
| [0008](0008-management-cli-doctor.md) | Management CLI (`githubie.exe`) with `doctor` diagnostics |
| [0009](0009-windows-service-via-sc.md) | Windows Service management via fixed `sc.exe` invocation |
| [0010](0010-git-data-api-tag-creation.md) | Two-step Git Data API tag creation (GitHub has no single-call tag endpoint) |
| [0011](0011-snake-case-tool-parameter-names.md) | snake_case MCP tool parameter names via literal C# identifiers |
| [0012](0012-configuration-only-repository-registration.md) | Superseded Phase 1 configuration-file-only repository registration |
| [0013](0013-msi-directory-acl-grants.md) | Explicit ACL grants on MSI-created directories (fixes `auth set` failing after a fresh install) |
| [0014](0014-approved-atomic-history-rewrite.md) | Out-of-band approved, atomic, force-with-lease history rewrite for explicit refs |
| [0015](0015-draft-first-github-release-publication.md) | Draft-first GitHub Release publication with bounded local assets |
| [0016](0016-approved-mcp-repository-registration.md) | Out-of-band approved MCP registration with GitHub identity derived from the local remote |
| [0023](0023-retry-safe-release-and-tag-management.md) | Retry-safe Release asset management and policy-bound Tag deletion |
| [0024](0024-bounded-pull-request-mergeability-polling.md) | Bounded retry-aware pull-request mergeability classification |
| [0025](0025-sqlite-repository-configuration-store.md) | SQLite repository configuration with one-time import from legacy JSON |
| [0026](0026-explicit-branch-source.md) | Required explicit branch creation source; no implicit default |
| [0027](0027-explicit-tag-source.md) | Required explicit tag creation source; no implicit default |
| [0028](0028-moyai-github-release-lifecycle.md) | Moyai-compatible draft-first GitHub Release lifecycle |
| [0029](0029-moyai-provider-assertion.md) | Operation-bound Moyai Provider Assertions with persistent replay protection |
| [0030](0030-per-repository-commit-author.md) | Per-repository commit author independent of the Windows service account |
| [0031](0031-approved-github-repository-creation.md) | Approved GitHub repository creation with optional local linking and registration |
| [0032](0032-git-remote-resolution.md) | Git remote resolution by repository URL (Moyai Repository Provider Contract) |
| [0033](0033-approved-moyai-project-mapping.md) | Approved Moyai project mapping applied without a service restart |
| [0034](0034-path-selective-stash.md) | Path-selective local Git stash |
| [0035](0035-repository-settings-read-partial-update.md) | Registered repository settings read and partial update |
| [0036](0036-configurable-pull-request-routes.md) | Approved per-repository pull request route allowlists with legacy defaults |
| [0037](0037-local-branch-create-provider-capability.md) | Explicit capability for local branch creation, distinct from remote branch creation |
| [0039](0039-current-branch-local-commits.md) | Current-branch ordinary/selected commits independent of branch policy with atomic ref verification |
| [0038](0038-pr-create-provider-capability.md) | Explicit provider capability and contract for pull request creation |
| [0040](0040-user-session-host.md) | Same-process user host/tray, fresh profiles, protected connections and atomic registration |
| [0041](0041-single-canonical-configuration.md) | Single canonical machine configuration including host modes and autostart |
| [0042](0042-windows-owner-authentication.md) | Explicit Windows owner authentication and unsigned operation coverage |
| [0043](0043-pull-request-merge-provider.md) | Conditional PR merge, actual SHA metadata and non-replayed reconciliation |
| [0044](0044-github-branch-protection.md) | GitHub branch protection with explicit approval and preservation of existing rules |

| [0045](0045-githubiemcp-client.md) | Dedicated MCP client delegates to the existing CLI and never starts the server |

| [0046](0046-pr-source-publication-integration.md) | PR source publication integrated with owner authentication, route policy and the current user host |

ADRs are written in English. Public guides are maintained in English with Japanese translations.




| [0047](0047-pr-publication-source-allowlist.md) | Independent exact publication source permission AND PR route, default deny, explicit migration |
| [0048](0048-approved-repository-relocation.md) | Approved local-root relocation keeping token, policy and Moyai mapping |
| [0049](0049-desktop-settings-and-startup-updates.md) | Desktop settings and signed MSI startup updates |
| [0050](0050-local-branch-merge.md) | Explicit local merge into the current branch without push; conflicts abort unchanged unless every path is resolved |
| [0051](0051-tray-server-lifecycle.md) | Independent tray Server start/stop, readiness LED and embedded H icon |
| [0052](0052-utf8-stdio-and-explicit-release-tags.md) | UTF-8 stdio bridge with JSON-RPC parse errors; release PATCHes always send the tag and retag only to existing allowed tags |
| [0053](0053-delete-github-placeholder-tags.md) | `github_tag_delete` also accepts GitHub placeholder tags `untagged-<20 hex>` not used by a published release |
| [0054](0054-tray-icon-status-lamp.md) | Bottom-right server-state lamp on the tray icon, shared colors with Itoguruma/Moyai/Kotodama and state tooltip |
| [0055](0055-logon-task-autostart.md) | Sign-in startup through a per-user Task Scheduler logon task instead of the HKCU Run entry |
