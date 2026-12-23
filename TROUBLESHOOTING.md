# Troubleshooting

[English](TROUBLESHOOTING.md) | [日本語](TROUBLESHOOTING.ja.md)

## 2.0 user host

Use the [canonical user-host guide](USER_HOST.md) for 2.0 installation, paths, CLI/MCP registration, startup, security, uninstall and recovery. Binaries stay in `C:\Githubie`; mutable data is per user. Old Service settings/tokens are not imported: re-register repositories and credentials. `configure codex|claude` registers a credential-free stdio command.

If the tray does not appear after sign-in, run `githubie host status` and `githubie autostart status`. Start the host with `githubie host start`; if startup is `disabled`, run `githubie autostart on`. Up to 2.2.7.0 startup used the HKCU `Run` entry, which Windows skips when Explorer crashes during sign-in. Later versions use the Task Scheduler task `Githubie.UserHost-<user SID>`; its last run time and result are shown in Task Scheduler.

## 1.x reference and recovery

The following Service paths, direct token input and installation procedures describe 1.x. The 2.0 guide above takes precedence. Unchanged typed MCP tool argument/result schemas still apply to 2.0. Historical acceptance statements apply only to their stated versions.

## Repository and Git Errors

| Error | Cause and recovery |
| --- | --- |
| `repository_not_found` / `repository_not_allowed` | Call `list_projects` and use a registered ID. A failed `github_push` also returns registered IDs in `error.candidates`. |
| `local_root_not_found` / `git_metadata_not_found` | Correct `local_root` and ensure its `.git` directory exists. |
| `reparse_point_detected` | Configure the physical path without a symlink or junction. |
| `provider_remote_mismatch` | Make the named Git remote match the configured GitHub owner and repository, or pass the correct `remote`. |
| `provider_remote_not_found` | Add an HTTPS remote for the repository, for example `git remote add github-origin-https https://github.com/OWNER/REPOSITORY.git`. With `error.provider.code` `remote_https_required`, change the SSH remote to HTTPS. |
| `provider_remote_ambiguous` | Pass `remote`, or name exactly one matching remote `github-origin-https`. |
| `remote_https_required` (registration) | Change the Git remote to `https://github.com/OWNER/REPOSITORY.git`; SSH remotes are not accepted. |
| `repository_already_exists` | `github_repository_create` found a GitHub repository with the same name; choose another name or register the existing repository with `github_repository_register`. |
| `remote_already_configured` | `github_repository_create` does not rewrite an existing `origin`; use `github_repository_register` for a repository that already points to GitHub. |
| `token_unavailable` | No token is stored for the repository ID and none was entered; enter a token that can create repositories for the owner. |
| `permission_denied` (repository creation) | The token cannot create repositories for the user or organization; read `error.diagnostic` and use a token with that permission. |
| `detached_head` | Check out an existing intended branch explicitly; Githubie does not create or switch one. |
| `current_branch_changed` / `expected_head_mismatch` | Re-read the current branch, HEAD and diff before preparing a new commit. |
| `repository_busy` | Another operation owns a lock or the index is unavailable. Check its owner; never delete an active lock to bypass it. |
| `commit_in_progress` | Complete or abort the existing merge/rebase/cherry-pick/revert using its explicit workflow. |
| `commit_result_unknown` | Inspect branch HEAD, index and reflog before recovery; never automatically repeat the commit. |
| `git_not_found` / `git_failed` | Install Git for Windows, check `PATH`, inspect `diagnostic` and `exit_code`, then use `correlation_id` to locate the audit event if needed. |
| `authentication_failed` / `permission_denied` | Refresh the configured credential or grant the required repository permission. |
| `network_error` | Check DNS, proxy, TLS, and network connectivity, then retry. |
| `remote_unavailable` | Verify the configured repository, remote, and ref. |
| `non_fast_forward` | Fetch and reconcile remote changes before retrying. |
| `working_tree_dirty` | Commit or stash changes when clean-tree enforcement is enabled. |
| `unresolved_conflicts` | Resolve all merge conflicts before creating a local branch. |
| `local_branch_already_exists` | Choose a destination branch name that does not already exist locally. |
| `branch_source_not_found` | Specify an existing local branch or tag, or a complete 40-character commit SHA present locally. Remote refs are not resolved. |
| `branch_protection_denied` | GitHub branch protection or a repository ruleset rejected the rewrite. Review the target ref's rules and force-push policy. |
| `token_permission_denied` | The configured token lacks repository write permission. Reissue or update the token, then run `auth test`. |
| `workflow_permission_denied` | The rewrite changes workflow files but the token lacks workflow permission. Grant the required workflow permission. |
| `lease_conflict` | The remote ref changed after planning. Fetch again and repeat dry-run with the current remote SHA. |
| `atomic_not_supported` | The remote cannot apply all ref updates atomically. Githubie does not fall back to partial updates. |

`repo status` and `github_repository_status` return up to 20 `working_tree_changes` entries containing only the two-character porcelain status and repository-relative path. No file content is returned. A file ignored only by an interactive user's global Git excludes may still appear when the LocalSystem service evaluates the repository; add operational exclusions to the repository `.gitignore` when all execution identities must share them.
| `branch_not_allowed` / `protected_branch` | Use an allowed branch and the configured pull-request route. |
| `nothing_to_push` | Create a local commit before pushing. |
| `non_fast_forward` | Resolve divergence manually; Githubie only performs fast-forward pulls. |

## GitHub API Errors

| Error | Cause and recovery |
| --- | --- |
| `workflow_not_allowed` / `workflow_ref_not_allowed` | Use a workflow and ref declared in the repository `workflows` policy. |
| `workflow_input_invalid` | Supply only configured keys with valid types, required values, and lengths. |
| `workflow_concurrency_limit` | Wait for the active dispatch to finish, then retry. |
| `workflow_run_not_found` | Verify the run ID and repository. |
| `workflow_run_correlation_failed` | List runs and identify the result manually; do not dispatch again until ambiguity is resolved. |
| `authentication_failed` | Replace an absent, revoked, or invalid token. |
| `permission_denied` / `token_scope_missing` | Grant the fine-grained PAT the required repository permissions. |
| `rate_limited` / `secondary_rate_limited` | Wait for reset or reduce request frequency. |
| `branch_not_found` / `pull_request_not_found` / `tag_not_found` | Verify the requested identifier with the corresponding list tool. |
| `branch_source_invalid` | Specify a nonblank source branch name or full 40-character commit SHA. Branch creation never selects a default. |
| `branch_source_not_found` | The explicit source commit does not exist in the configured repository. Verify the full SHA and repository. No ref was created. |
| `tag_source_invalid` | Specify a nonblank literal branch name or full 40-character commit SHA. Tags and revision expressions such as `HEAD~1` are not accepted, and tag creation never selects a default. |
| `tag_source_not_found` | The explicit source branch or commit does not exist in the configured repository. Verify the source and repository. No tag was created. |
| `pull_request_not_open` / `pull_request_not_mergeable` | Verify state and resolve conflicts before merging. `pull_request_not_mergeable` is returned only for confirmed conflicts. |
| `mergeability_calculating` | Status is `calculating_retryable`; wait `retry_after_seconds` and call `github_pr_get` or merge again. |
| `mergeability_unknown` | Status is `unknown_retryable`; GitHub could not yet classify the result, including a merge rejected with 409 (for example a modified head branch). Read `error.diagnostic`, wait `retry_after_seconds`, and recheck. |
| `pull_request_blocked` | Required reviews, checks, draft state, branch rules, or update requirements block merging; satisfy them before retrying. |
| `pull_request_merge_rejected` | GitHub reported the pull request as mergeable but the merge API rejected it with 405 (for example a disallowed merge method or repository rules). Retrying does not help; read the GitHub HTTP status and `message` in `error.diagnostic`, fix the cause, then merge again. |
| `pull_request_route_not_allowed` | Use the configured `develop_branch` to `main_branch` route. |
| `pull_request_state_not_allowed` | A merged pull request cannot be closed or reopened. Verify its current state. |
| `pull_request_comment_invalid` | Supply a non-empty comment body of at most 65,536 characters. |
| `pull_request_review_invalid` | Supply a review body of at most 65,536 characters; change requests require a non-empty body. |
| `tag_invalid` / `tag_already_exists` / `tag_target_not_allowed` | Check `tag_pattern`, uniqueness, and the configured release target branch. |
| `tag_in_use_by_release` | A published release uses the GitHub placeholder tag (`untagged-…`) you tried to delete. Retag the release with `github_release_update` `tag_name` first, then delete the tag. |
| `release_not_found` | Verify the tag or Release ID with `github_release_list`. |
| `release_already_exists` | Inspect the existing Release; only a matching draft can be resumed by `github_release_create`. |
| `release_asset_already_exists` | Retry without that file or explicitly set `replace_existing=true`. |
| `release_asset_invalid` / `release_asset_not_found` / `release_upload_failed` | Use one to ten repository-local MSI, ZIP, `.sha256`, `SHA256SUMS.txt`, or `.ps1` files and retry while the Release is a draft. |
| `network_error` / `timeout` / `github_api_error` | Check connectivity, GitHub status, and the audit error code, then retry. |

## Startup and Authentication

If the server exits immediately, run `githubie.exe config check`. If MCP is unreachable, verify service status and the configured port/path. For `auth set` ACL failures from pre-`1.0.0.0` installations, upgrade the MSI. If a pasted token is unexpectedly long or authentication fails immediately, delete it and enter it again.
# Approval prompt diagnostics

If repository registration or history rewrite returns `approval_unavailable`, inspect the daily Githubie log. Session lookup, process launch failures, and empty prompt responses are logged separately. The prompt targets an active Windows session for both console and Remote Desktop connections. A genuine unanswered prompt returns `approval_timed_out`; launch and protocol failures are not reported as `approval_denied`.
