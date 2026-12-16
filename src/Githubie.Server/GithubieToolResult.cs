using System.Text.Json.Serialization;
using Githubie.Application.Git;
using Githubie.Application.GitHub;
using Githubie.Application.Repositories;

namespace Githubie.Server;

/// <summary>
/// MCP Toolが返す共通の構造化結果です。内部エラー詳細・スタックトレース・HTTP応答本文は露出しません。
/// </summary>
public sealed record GithubieToolResult<T>(bool Ok, string Operation, string Repository, T? Data, GithubieToolError? Error)
{
    public static GithubieToolResult<T> Success(string operation, string repository, T data) =>
        new(true, operation, repository, data, null);

    public static GithubieToolResult<T> Failure(string operation, string repository, GithubieToolError error) =>
        new(false, operation, repository, default, error);
}

/// <summary>Repository Settings read response payload. Keeps the public contract under data.settings.</summary>
public sealed record RepositorySettingsReadInfo(
    [property: JsonPropertyName("settings")] RepositorySettings Settings);

/// <summary>
/// MCP Toolのエラーを表す固定コード + 人間可読メッセージです。
/// </summary>
public sealed record GithubieToolError(string Code, string Message, bool Retryable = false, string? Recommendation = null)
{
    public string Summary => Message;

    public string CommonCode { get; init; } = GithubieCommonErrorCode.ProviderError;

    public string Outcome { get; init; } = GithubieOperationOutcome.Failed;

    public string SuggestedAction { get; init; } = GithubieSuggestedAction.InspectProviderError;

    public string CorrelationId { get; init; } = Guid.NewGuid().ToString("N");

    public string? Status { get; init; }

    public int? RetryAfterSeconds { get; init; }

    public string? Diagnostic { get; init; }

    public int? ExitCode { get; init; }

    public IReadOnlyList<string>? Candidates { get; init; }

    /// <summary>Provider固有の詳細コードです。共通コードと異なる場合だけ設定します（例: `remote_https_required`）。</summary>
    public string? ProviderCode { get; init; }

    public GithubieProviderError Provider => new("Githubie", ProviderCode ?? Code, Diagnostic, ExitCode, Recommendation);
}

public sealed record GithubieProviderError(string Name, string Code, string? Diagnostic, int? ExitCode, string? Recommendation);

public static class GithubieOperationOutcome
{
    public const string NotExecuted = "not_executed";
    public const string Failed = "failed";
    public const string Unknown = "unknown";
}

public static class GithubieCommonErrorCode
{
    public const string AuthenticationRequired = "AUTHENTICATION_REQUIRED";
    public const string PermissionDenied = "PERMISSION_DENIED";
    public const string PolicyRejected = "POLICY_REJECTED";
    public const string Conflict = "CONFLICT";
    public const string NetworkError = "NETWORK_ERROR";
    public const string ResultUnknown = "RESULT_UNKNOWN";
    public const string ProviderError = "PROVIDER_ERROR";
}

public static class GithubieSuggestedAction
{
    public const string ConfigureAuthentication = "configure_authentication";
    public const string VerifyPermissions = "verify_permissions";
    public const string InspectPolicy = "inspect_policy";
    public const string FetchAndReconcile = "fetch_and_reconcile";
    public const string Retry = "retry";
    public const string CheckStatus = "check_status";
    public const string InspectProviderError = "inspect_provider_error";
}

/// <summary>
/// <see cref="GitGatewayError"/> / <see cref="GitHubError"/>をMCP Tool向けの固定エラーコードへ変換します。
/// </summary>
public static class GithubieToolResultMapper
{
    public static GithubieToolError MapError(GitHubError error) => MapGitHubError(error);

    public static GithubieToolResult<T> Map<T>(string operation, string repository, GitGatewayResult<T> result) =>
        result.IsSuccess
            ? GithubieToolResult<T>.Success(operation, repository, result.Value!)
            : GithubieToolResult<T>.Failure(
                operation,
                repository,
                ApplyGitContract(operation, result.Error!.Value, MapGitError(result.Error.Value)) with
                {
                    CorrelationId = result.CorrelationId ?? Guid.NewGuid().ToString("N"),
                    Diagnostic = result.Diagnostic,
                    ExitCode = result.ExitCode,
                    Candidates = result.Candidates,
                });

    private static GithubieToolError ApplyGitContract(string operation, GitGatewayError source, GithubieToolError error)
    {
        var isPush = string.Equals(operation, "github_push", StringComparison.Ordinal)
            || string.Equals(operation, "push", StringComparison.Ordinal);

        return source switch
        {
            GitGatewayError.CommitResultUnknown => error with { CommonCode = GithubieCommonErrorCode.ResultUnknown, Outcome = GithubieOperationOutcome.Unknown, Retryable = false, SuggestedAction = GithubieSuggestedAction.CheckStatus },
            GitGatewayError.DetachedHead or GitGatewayError.CurrentBranchChanged or GitGatewayError.ExpectedHeadMismatch or GitGatewayError.RepositoryBusy or GitGatewayError.CommitInProgress => error with { CommonCode = GithubieCommonErrorCode.Conflict, Outcome = GithubieOperationOutcome.NotExecuted, SuggestedAction = GithubieSuggestedAction.CheckStatus },
            GitGatewayError.AuthenticationFailed => error with { CommonCode = GithubieCommonErrorCode.AuthenticationRequired, Outcome = GithubieOperationOutcome.NotExecuted, SuggestedAction = GithubieSuggestedAction.ConfigureAuthentication },
            GitGatewayError.TokenPermissionDenied or GitGatewayError.WorkflowPermissionDenied or GitGatewayError.PermissionDenied => error with { CommonCode = GithubieCommonErrorCode.PermissionDenied, SuggestedAction = GithubieSuggestedAction.VerifyPermissions },
            GitGatewayError.ProtectedBranch or GitGatewayError.BranchProtectionDenied => error with { CommonCode = GithubieCommonErrorCode.PolicyRejected, SuggestedAction = GithubieSuggestedAction.InspectPolicy },
            GitGatewayError.NonFastForward or GitGatewayError.LeaseConflict => error with { CommonCode = GithubieCommonErrorCode.Conflict, SuggestedAction = GithubieSuggestedAction.FetchAndReconcile },
            GitGatewayError.NetworkError or GitGatewayError.RemoteUnavailable when isPush => error with { CommonCode = GithubieCommonErrorCode.ResultUnknown, Outcome = GithubieOperationOutcome.Unknown, Retryable = false, SuggestedAction = GithubieSuggestedAction.CheckStatus },
            GitGatewayError.GitTimedOut or GitGatewayError.GitCancelled or GitGatewayError.GitFailed when isPush => error with { CommonCode = GithubieCommonErrorCode.ResultUnknown, Outcome = GithubieOperationOutcome.Unknown, Retryable = false, SuggestedAction = GithubieSuggestedAction.CheckStatus },
            GitGatewayError.NetworkError => error with { CommonCode = GithubieCommonErrorCode.NetworkError, SuggestedAction = GithubieSuggestedAction.Retry },
            GitGatewayError.MergeConflict or GitGatewayError.ExpectedSourceMismatch or GitGatewayError.FastForwardNotPossible
                or GitGatewayError.NothingToMerge
                => error with { CommonCode = GithubieCommonErrorCode.Conflict, Outcome = GithubieOperationOutcome.NotExecuted, SuggestedAction = GithubieSuggestedAction.CheckStatus },
            GitGatewayError.InvalidMergeRequest or GitGatewayError.MergeResolutionInvalid or GitGatewayError.MergeSourceNotFound
                => error with { Outcome = GithubieOperationOutcome.NotExecuted },
            _ => error,
        };
    }

    public static GithubieToolResult<T> Map<T>(string operation, string repository, GitHubResult<T> result) =>
        result.IsSuccess
            ? GithubieToolResult<T>.Success(operation, repository, result.Value!)
            : GithubieToolResult<T>.Failure(
                operation,
                repository,
                ApplyGitHubContract(operation, result.Error!.Value, MapGitHubError(result.Error.Value)) with
                {
                    CorrelationId = result.CorrelationId ?? Guid.NewGuid().ToString("N"),
                    Diagnostic = result.Diagnostic,
                });

    public static GithubieToolResult<RepositoryCreateInfo> Map(
        string operation,
        string repository,
        RepositoryCreateResult result) =>
        result.IsSuccess
            ? GithubieToolResult<RepositoryCreateInfo>.Success(operation, repository, result.Value!)
            : GithubieToolResult<RepositoryCreateInfo>.Failure(
                operation, repository, MapRegistrationError(result.Error!.Value) with { Diagnostic = result.Diagnostic });

    public static GithubieToolResult<RepositoryRegistrationInfo> Map(
        string operation,
        string repository,
        RepositoryRegistrationResult result) =>
        result.IsSuccess
            ? GithubieToolResult<RepositoryRegistrationInfo>.Success(operation, repository, result.Value!)
            : GithubieToolResult<RepositoryRegistrationInfo>.Failure(
                operation, repository, MapRegistrationError(result.Error!.Value));

    public static GithubieToolResult<RepositoryRelocateInfo> Map(
        string operation,
        string repository,
        RepositoryRelocateResult result) =>
        result.IsSuccess
            ? GithubieToolResult<RepositoryRelocateInfo>.Success(operation, repository, result.Value!)
            : GithubieToolResult<RepositoryRelocateInfo>.Failure(
                operation, repository, MapRegistrationError(result.Error!.Value));

    public static GithubieToolResult<RepositoryMutationInfo> Map(
        string operation,
        string repository,
        RepositoryMutationResult result) =>
        result.IsSuccess
            ? GithubieToolResult<RepositoryMutationInfo>.Success(operation, repository, result.Value!)
            : GithubieToolResult<RepositoryMutationInfo>.Failure(
                operation, repository, MapMutationError(result.Error!.Value));

    private static GithubieToolError MapMutationError(RepositoryMutationError error) => error switch
    {
        RepositoryMutationError.InvalidRepositoryId => new("invalid_repository_id", "Repository ID is invalid."),
        RepositoryMutationError.RepositoryNotRegistered => new("repository_not_registered", "Repository is not registered."),
        RepositoryMutationError.InvalidPolicy => new("invalid_policy", "Repository branch policy is invalid."),
        RepositoryMutationError.InvalidAuthorIdentity => new("invalid_author_identity", "Commit author name and email must be supplied together and be valid."),
        RepositoryMutationError.ApprovalDenied => new("approval_denied", "Repository update was denied."),
        RepositoryMutationError.ApprovalTimedOut => new("approval_timed_out", "Repository update approval timed out."),
        RepositoryMutationError.ApprovalUnavailable => new("approval_unavailable", "The approval prompt could not be displayed."),
        RepositoryMutationError.PersistenceFailed => new("persistence_failed", "Repository configuration could not be saved."),
        RepositoryMutationError.DuplicateRepositoryId => new("duplicate_repository_id", "The new Repository ID is already registered."),
        RepositoryMutationError.TokenNotFound => new("token_not_found", "The source Repository has no stored token."),
        RepositoryMutationError.CredentialMigrationFailed => new("credential_migration_failed", "The encrypted token could not be migrated."),
        RepositoryMutationError.InvalidMoyaiProjectId => new("invalid_moyai_project_id", "Moyai Project UUID must not be empty."),
        RepositoryMutationError.DuplicateMoyaiProjectId => new("duplicate_moyai_project_id", "The Moyai Project UUID is used by another repository or differs from the administrator mapping.", false,
            "Check the UUID with Moyai list_projects; administrator mappings in provider_authentication.projects take precedence."),
        _ => new("internal", "Repository mutation failed."),
    };

    private static GithubieToolError MapRegistrationError(RepositoryRegistrationError error) => error switch
    {
        RepositoryRegistrationError.InvalidRepositoryId => new("invalid_repository_id", "Repository ID is invalid."),
        RepositoryRegistrationError.DuplicateRepositoryId => new("duplicate_repository_id", "Repository ID is already registered."),
        RepositoryRegistrationError.InvalidLocalRoot => new("invalid_local_root", "Local repository root is invalid or missing."),
        RepositoryRegistrationError.GitMetadataNotFound => new("git_metadata_not_found", "Local root does not contain Git metadata."),
        RepositoryRegistrationError.ReparsePointDetected => new("reparse_point_detected", "Local root path contains a symlink or junction."),
        RepositoryRegistrationError.InvalidRemote => new("invalid_remote", "Git remote is missing or invalid."),
        RepositoryRegistrationError.NonGitHubRemote => new("non_github_remote", "Git remote does not point to github.com."),
        RepositoryRegistrationError.RemoteHttpsRequired => new("remote_https_required", "Git remote must use an HTTPS GitHub URL."),
        RepositoryRegistrationError.GitFailed => new("git_failed", "Git remote validation failed."),
        RepositoryRegistrationError.InvalidAuthorIdentity => new("invalid_author_identity", "Commit author name and email must be supplied together and be valid."),
        RepositoryRegistrationError.ApprovalDenied => new("approval_denied", "Repository registration was denied."),
        RepositoryRegistrationError.ApprovalTimedOut => new("approval_timed_out", "Repository registration approval timed out."),
        RepositoryRegistrationError.ApprovalUnavailable => new("approval_unavailable", "The approval prompt could not be displayed."),
        RepositoryRegistrationError.PersistenceFailed => new("persistence_failed", "Repository configuration could not be saved."),
        RepositoryRegistrationError.InvalidMoyaiProjectId => new("invalid_moyai_project_id", "Moyai Project UUID must not be empty."),
        RepositoryRegistrationError.DuplicateMoyaiProjectId => new("duplicate_moyai_project_id", "The Moyai Project UUID is used by another repository or differs from the administrator mapping.", false,
            "Check the UUID with Moyai list_projects; administrator mappings in provider_authentication.projects take precedence."),
        RepositoryRegistrationError.InvalidGitHubName => new("invalid_github_name", "GitHub owner or repository name is invalid."),
        RepositoryRegistrationError.InvalidVisibility => new("invalid_visibility", "Visibility must be private or public."),
        RepositoryRegistrationError.RemoteAlreadyConfigured => new(
            "remote_already_configured",
            "The local repository already has an origin remote.",
            false,
            "Use github_repository_register for a repository whose remote already points to GitHub."),
        RepositoryRegistrationError.TokenUnavailable => new(
            "token_unavailable",
            "No GitHub token is stored for the repository ID and none was entered.",
            false,
            "Enter a token that can create repositories for the owner, then run the tool again."),
        RepositoryRegistrationError.GitHubAuthenticationFailed => new("authentication_failed", "GitHub authentication failed.")
        {
            CommonCode = GithubieCommonErrorCode.AuthenticationRequired,
            SuggestedAction = GithubieSuggestedAction.ConfigureAuthentication,
        },
        RepositoryRegistrationError.GitHubPermissionDenied => new(
            "permission_denied",
            "The token cannot create repositories for the owner.",
            false,
            "Use a token with repository creation permission for the user or organization.")
        {
            CommonCode = GithubieCommonErrorCode.PermissionDenied,
            SuggestedAction = GithubieSuggestedAction.VerifyPermissions,
        },
        RepositoryRegistrationError.GitHubRepositoryAlreadyExists => new(
            "repository_already_exists",
            "A repository with the same name already exists on GitHub.",
            false,
            "Choose another name, or register the existing repository with github_repository_register.")
        {
            CommonCode = GithubieCommonErrorCode.Conflict,
        },
        RepositoryRegistrationError.GitHubFailed => new("github_api_error", "GitHub API returned an error."),
        RepositoryRegistrationError.RepositoryNotRegistered => new("repository_not_registered", "Repository is not registered."),
        RepositoryRegistrationError.RemoteMismatch => new("remote_mismatch", "The Git remote at the new local root does not point to the registered GitHub repository.", false,
            "Choose the local clone of the registered repository, or fix its remote URL before relocating."),
        _ => new("internal", "Repository registration failed."),
    };

    private static GithubieToolError MapGitError(GitGatewayError error) => error switch
    {
        GitGatewayError.RepositoryNotFound => new("repository_not_found", "Repository is not registered."),
        GitGatewayError.RepositoryNotAllowed => new("repository_not_allowed", "Repository is not in the allowlist."),
        GitGatewayError.LocalRootNotFound => new("local_root_not_found", "Local repository root was not found."),
        GitGatewayError.GitMetadataNotFound => new("git_metadata_not_found", "Local root does not contain a .git directory."),
        GitGatewayError.ReparsePointDetected => new("reparse_point_detected", "Local root path contains a symlink or junction."),
        GitGatewayError.RemoteMismatch => new("provider_remote_mismatch", "The Git remote URL does not match the registered GitHub repository.", false,
            "Specify a remote whose URL points to the registered repository, or omit remote to resolve it automatically."),
        GitGatewayError.RemoteHttpsRequired => new("provider_remote_not_found", "The Git remote does not use an HTTPS GitHub URL, which Githubie requires.", false,
            "Use an HTTPS remote such as github-origin-https.")
        {
            ProviderCode = "remote_https_required",
        },
        GitGatewayError.RemoteNotFound => new("provider_remote_not_found", "No Git remote matches the registered GitHub repository, or the specified remote does not exist.", false,
            "Add an HTTPS remote for the registered repository (recommended name: github-origin-https)."),
        GitGatewayError.RemoteAmbiguous => new("provider_remote_ambiguous", "Several Git remotes match the registered GitHub repository.", false,
            "Specify remote, or name exactly one of them github-origin-https."),
        GitGatewayError.GitNotFound => new("git_not_found", "git executable was not found."),
        GitGatewayError.GitFailed => new("git_failed", "Git command failed."),
        GitGatewayError.GitTimedOut => new("timeout", "Git command timed out."),
        GitGatewayError.GitCancelled => new("git_failed", "Git command was cancelled."),
        GitGatewayError.NetworkError => new("network_error", "Git could not reach the remote service.", true, "Check DNS, proxy, TLS, and network connectivity, then retry."),
        GitGatewayError.RemoteUnavailable => new("remote_unavailable", "The configured remote or remote ref is unavailable.", false, "Verify the configured repository, remote, and ref before retrying."),
        GitGatewayError.AuthenticationFailed => new("authentication_failed", "Git authentication failed.", false, "Refresh or replace the configured credential, then retry."),
        GitGatewayError.WorkingTreeDirty => new("working_tree_dirty", "Working tree has uncommitted changes."),
        GitGatewayError.UnresolvedConflicts => new("unresolved_conflicts", "Resolve merge conflicts before creating a local branch."),
        GitGatewayError.NothingToCommit => new("nothing_to_commit", "Working tree has no changes to commit."),
        GitGatewayError.InvalidSelectedCommitPatch => new("selected_commit_patch_invalid", "The selected unified diff patch is invalid or does not apply to the expected HEAD."),
        GitGatewayError.StagedChangesPresent => new("staged_changes_present", "Commit selected changes after clearing existing staged changes."),
        GitGatewayError.ExpectedHeadMismatch => new("expected_head_mismatch", "Repository HEAD changed after the selected diff was prepared."),
        GitGatewayError.DetachedHead => new("detached_head", "Local commit requires a currently checked-out branch."),
        GitGatewayError.CurrentBranchChanged => new("current_branch_changed", "The current branch changed before the commit could be recorded."),
        GitGatewayError.RepositoryBusy => new("repository_busy", "Repository HEAD or index is locked or unavailable."),
        GitGatewayError.CommitResultUnknown => new("commit_result_unknown", "Inspect the branch ref and index before another commit; the commit result could not be established."),
        GitGatewayError.CommitInProgress => new("commit_in_progress", "Complete or abort the existing merge, rebase, cherry-pick or revert before an ordinary local commit."),
        GitGatewayError.InvalidStashPath => new("stash_path_invalid", "A stash path is not a safe repository-relative path."),
        GitGatewayError.InvalidStashReference => new("stash_reference_invalid", "The stash ID is not present in this repository."),
        GitGatewayError.InvalidStashMessage => new("stash_message_invalid", "The stash message is invalid."),
        GitGatewayError.NothingToStash => new("nothing_to_stash", "No matching changes were available to stash."),
        GitGatewayError.AuthorIdentityMissing => new("author_identity_missing", "Commit author name and email are not configured.", false,
            "Set commit_author_name and commit_author_email with github_repository_update, or set repository-local user.name and user.email."),
        GitGatewayError.BranchNotAllowed => new("branch_not_allowed", "Branch is not allowed for this operation."),
        GitGatewayError.BranchNotFound => new("branch_not_found", "The requested local branch does not exist."),
        GitGatewayError.BranchSourceNotFound => new("branch_source_not_found", "The requested local branch, tag, or commit source does not exist."),
        GitGatewayError.LocalBranchAlreadyExists => new("local_branch_already_exists", "The destination local branch already exists."),
        GitGatewayError.ProtectedBranch => new("protected_branch", "Direct push to a protected branch is not allowed."),
        GitGatewayError.InvalidRef => new("invalid_ref", "The supplied Git ref is invalid."),
        GitGatewayError.DuplicateRef => new("duplicate_ref", "A history rewrite ref was specified more than once."),
        GitGatewayError.LeaseConflict => new("lease_conflict", "A remote ref changed or does not match the expected SHA."),
        GitGatewayError.AtomicNotSupported => new("atomic_not_supported", "The remote or local commit platform does not support the required atomic update."),
        GitGatewayError.BranchProtectionDenied => new("branch_protection_denied", "A branch protection rule or repository ruleset rejected the history rewrite."),
        GitGatewayError.TokenPermissionDenied => new("token_permission_denied", "The configured token does not have permission to update the repository."),
        GitGatewayError.WorkflowPermissionDenied => new("workflow_permission_denied", "The token cannot update workflow files; grant the required workflow permission."),
        GitGatewayError.ApprovalDenied => new("approval_denied", "The history rewrite was denied."),
        GitGatewayError.ApprovalTimedOut => new("approval_timed_out", "The history rewrite approval timed out."),
        GitGatewayError.ApprovalUnavailable => new("approval_unavailable", "The approval prompt could not be displayed."),
        GitGatewayError.PermissionDenied => new("permission_denied", "GitHub denied the Git operation.", false, "Verify repository and token permissions before retrying."),
        GitGatewayError.NothingToPush => new("nothing_to_push", "There is nothing to push."),
        GitGatewayError.NonFastForward => new("non_fast_forward", "The remote contains changes that prevent a fast-forward operation.", false, "Fetch and reconcile the remote changes before retrying."),
        GitGatewayError.InvalidMergeRequest => new("merge_request_invalid", "The merge request is invalid. Specify branch, 40-character expected_head and expected_source_sha, source_kind, source and fast_forward explicitly."),
        GitGatewayError.MergeSourceNotFound => new("merge_source_not_found", "The specified merge source does not exist locally.", false, "Fetch or create the source ref, then retry with its exact SHA."),
        GitGatewayError.ExpectedSourceMismatch => new("expected_source_mismatch", "The merge source does not point to expected_source_sha. Nothing was changed."),
        GitGatewayError.NothingToMerge => new("nothing_to_merge", "The source is already contained in the current branch. Nothing was changed."),
        GitGatewayError.FastForwardNotPossible => new("fast_forward_not_possible", "fast_forward=only was requested, but the current branch cannot be fast-forwarded to the source. Nothing was changed."),
        GitGatewayError.MergeConflict => new("merge_conflict", "The merge has conflicts. Nothing was changed; error.candidates lists the conflicted paths that need an explicit resolution.", false,
            "Specify a resolution (current, source or content) for every listed path, or resolve the conflict another way."),
        GitGatewayError.MergeResolutionInvalid => new("merge_resolution_invalid", "A resolution names a path that is not conflicted, is duplicated, or is malformed. Nothing was changed."),
        _ => new("git_failed", "Git operation failed for an unclassified safe diagnostic category."),
    };

    private static GithubieToolError MapGitHubError(GitHubError error) => error switch
    {
        GitHubError.RepositoryNotFound => new("repository_not_found", "Repository is not registered."),
        GitHubError.RepositoryAlreadyExists => new("repository_already_exists", "A repository with the same name already exists on GitHub.")
        {
            CommonCode = GithubieCommonErrorCode.Conflict,
        },
        GitHubError.RepositoryDescriptionInvalid => new("repository_description_invalid", "Repository description must be at most 350 characters."),
        GitHubError.RepositoryTopicsInvalid => new("repository_topics_invalid", "Topics must be at most 20 unique values of 1-50 lowercase letters, digits or hyphens, each starting with a letter or digit.")
            { Outcome = GithubieOperationOutcome.NotExecuted, Retryable = false },
        GitHubError.WorkflowNotAllowed => new("workflow_not_allowed", "Workflow is not allowed by repository policy."),
        GitHubError.WorkflowRefNotAllowed => new("workflow_ref_not_allowed", "Workflow ref is not allowed by repository policy."),
        GitHubError.WorkflowInputInvalid => new("workflow_input_invalid", "Workflow inputs do not match the configured schema."),
        GitHubError.WorkflowConcurrencyLimit => new("workflow_concurrency_limit", "Workflow concurrency limit was reached.", true, "Wait for the active dispatch to finish, then retry."),
        GitHubError.WorkflowRunNotFound => new("workflow_run_not_found", "Workflow run was not found."),
        GitHubError.WorkflowRunCorrelationFailed => new("workflow_run_correlation_failed", "The dispatched workflow run could not be identified uniquely.", false, "List workflow runs and identify the run manually before dispatching again."),
        GitHubError.BranchNotFound => new("branch_not_found", "Branch was not found."),
        GitHubError.BranchSourceInvalid => new("branch_source_invalid", "An explicit source branch or full commit SHA is required."),
        GitHubError.BranchSourceNotFound => new("branch_source_not_found", "Source commit was not found."),
        GitHubError.BranchAlreadyExists => new("branch_already_exists", "Branch already exists."),
        GitHubError.BranchNotAllowed => new("branch_not_allowed", "Branch is not allowed by repository policy."),
        GitHubError.ProtectedBranch => new("protected_branch", "Protected branch cannot be deleted."),
        GitHubError.BranchProtectionNotFoundOrInaccessible => BranchProtectionPreflight("branch_protection_not_found_or_inaccessible", "GitHub did not expose a classic protection rule. Verify the branch and Administration permission.", GithubieCommonErrorCode.ProviderError, GithubieSuggestedAction.VerifyPermissions),
        GitHubError.BranchProtectionInvalidInput => BranchProtectionPreflight("branch_protection_invalid_input", "The branch or requested protection changes are invalid.", GithubieCommonErrorCode.ProviderError, GithubieSuggestedAction.InspectPolicy),
        GitHubError.BranchProtectionUnsupportedPolicy => BranchProtectionPreflight("branch_protection_unsupported_policy", "Existing or requested settings cannot be preserved safely; no change was sent.", GithubieCommonErrorCode.PolicyRejected, GithubieSuggestedAction.InspectPolicy),
        GitHubError.BranchProtectionChanged => BranchProtectionPreflight("branch_protection_changed", "Protection changed after review; read it again before approving another change.", GithubieCommonErrorCode.Conflict, GithubieSuggestedAction.CheckStatus),
        GitHubError.BranchProtectionApprovalDenied => BranchProtectionPreflight("branch_protection_approval_denied", "The user declined the protection change.", GithubieCommonErrorCode.PolicyRejected, GithubieSuggestedAction.InspectPolicy),
        GitHubError.BranchProtectionApprovalTimedOut => BranchProtectionPreflight("branch_protection_approval_timed_out", "The protection approval timed out.", GithubieCommonErrorCode.PolicyRejected, GithubieSuggestedAction.InspectPolicy),
        GitHubError.BranchProtectionApprovalUnavailable => BranchProtectionPreflight("branch_protection_approval_unavailable", "Interactive Desktop approval is unavailable.", GithubieCommonErrorCode.PolicyRejected, GithubieSuggestedAction.InspectPolicy),
        GitHubError.TagSourceInvalid => new("tag_source_invalid", "An explicit source branch or full commit SHA is required."),
        GitHubError.TagSourceNotFound => new("tag_source_not_found", "Source branch or commit was not found."),
        GitHubError.AuthenticationFailed => new("authentication_failed", "GitHub authentication failed."),
        GitHubError.PermissionDenied => new("permission_denied", "GitHub denied the operation."),
        GitHubError.TokenScopeMissing => new("token_scope_missing", "Personal Access Token is missing required permissions."),
        GitHubError.ApiError => new("github_api_error", "GitHub API returned an error."),
        GitHubError.RateLimited => new("rate_limited", "GitHub primary rate limit was exceeded."),
        GitHubError.SecondaryRateLimited => new("secondary_rate_limited", "GitHub secondary rate limit was exceeded."),
        GitHubError.InvalidResponse => new("github_api_error", "GitHub API returned an unexpected response."),
        GitHubError.PullRequestNotFound => new("pull_request_not_found", "Pull request was not found."),
        GitHubError.BranchProtectionResultUnknown => new("branch_protection_result_unknown", "Read the current protection state before attempting another change.")
        {
            CommonCode = GithubieCommonErrorCode.ResultUnknown,
            Outcome = GithubieOperationOutcome.Unknown,
            Retryable = false,
            SuggestedAction = GithubieSuggestedAction.CheckStatus,
        },
        GitHubError.PullRequestNumberInvalid => MergePreflight("pull_request_number_invalid", "Pull request number must be a positive Int32."),
        GitHubError.PullRequestMergeMethodInvalid => MergePreflight("merge_strategy_invalid", "Only merge, squash, rebase, or null for the repository default is supported."),
        GitHubError.PullRequestMergeMessageInvalid => MergePreflight("merge_message_invalid", "Merge message must be null or contain non-whitespace text."),
        GitHubError.ExpectedSourceCommitRequired => MergePreflight("expected_source_commit_required", "The expected source commit SHA is required for this connection."),
        GitHubError.ExpectedSourceCommitInvalid => MergePreflight("expected_source_commit_invalid", "Expected source commit must be a full 40-hex SHA."),
        GitHubError.ExpectedSourceCommitMismatch => MergePreflight("expected_source_commit_mismatch", "The pull request source commit changed.", GithubieCommonErrorCode.Conflict),
        GitHubError.PullRequestDraft => MergePreflight("pull_request_draft", "Draft pull requests cannot be merged.", GithubieCommonErrorCode.PolicyRejected),
        GitHubError.PullRequestMergeResultUnknown => new("pr_merge_result_unknown", "Reconcile the pull request and merge commit using a new read before any further mutation.")
        {
            CommonCode = GithubieCommonErrorCode.ResultUnknown,
            Outcome = GithubieOperationOutcome.Unknown,
            Retryable = false,
            SuggestedAction = GithubieSuggestedAction.CheckStatus,
        },
        GitHubError.PullRequestNotOpen => new("pull_request_not_open", "Pull request is not open."),
        GitHubError.PullRequestNotMergeable => new("pull_request_not_mergeable", "Pull request is not mergeable."),
        GitHubError.MergeabilityCalculating => new("mergeability_calculating", "GitHub is still calculating pull request mergeability.", true, "Wait briefly, then get the pull request again.")
        {
            Status = GitHubMergeabilityStatus.CalculatingRetryable,
            RetryAfterSeconds = 2,
        },
        GitHubError.MergeabilityUnknownRetryable => new("mergeability_unknown", "Pull request mergeability is temporarily unknown.", true, "Wait briefly, then get the pull request again.")
        {
            Status = GitHubMergeabilityStatus.UnknownRetryable,
            RetryAfterSeconds = 2,
        },
        GitHubError.PullRequestBlocked => new("pull_request_blocked", "Pull request merge is blocked by repository requirements.")
        {
            Status = GitHubMergeabilityStatus.Blocked,
        },
        GitHubError.PullRequestMergeRejected => new(
            "pull_request_merge_rejected",
            "GitHub rejected the merge although the pull request is reported as mergeable.",
            false,
            "Read error.diagnostic for GitHub's reason (for example the allowed merge method or repository rules), fix the cause, then merge again.")
        {
            CommonCode = GithubieCommonErrorCode.PolicyRejected,
            SuggestedAction = GithubieSuggestedAction.InspectPolicy,
        },
        GitHubError.PullRequestRouteNotAllowed => new("pull_request_route_not_allowed", "Pull request route is not allowed."),
        GitHubError.PullRequestStateNotAllowed => new("pull_request_state_not_allowed", "A merged pull request cannot be closed or reopened."),
        GitHubError.PullRequestCommentInvalid => new("pull_request_comment_invalid", "Pull request comment body is invalid."),
        GitHubError.PullRequestReviewInvalid => new("pull_request_review_invalid", "Pull request review input or state is invalid."),
        GitHubError.IssueNotFound => new("issue_not_found", "Issue was not found or the number identifies a pull request."),
        GitHubError.TagNotFound => new("tag_not_found", "Tag was not found."),
        GitHubError.TagInvalid => new("tag_invalid", "Tag name does not match the allowed pattern."),
        GitHubError.TagAlreadyExists => new("tag_already_exists", "Tag already exists."),
        GitHubError.TagTargetNotAllowed => new("tag_target_not_allowed", "Tag target branch is not allowed."),
        GitHubError.TagDeleteFailed => new("tag_delete_failed", "Tag could not be deleted."),
        GitHubError.TagInUseByRelease => new("tag_in_use_by_release", "A published release uses this tag; it was not deleted."),
        GitHubError.ReleaseAlreadyExists => new("release_already_exists", "A release already exists for the tag."),
        GitHubError.ReleaseNotFound => new("release_not_found", "Release was not found."),
        GitHubError.ReleaseTagMismatch => new("release_tag_mismatch", "GitHub did not attach the release to the requested tag."),
        GitHubError.ReleaseNotDraft => new("release_not_draft", "Only draft releases can be deleted by this operation."),
        GitHubError.ReleaseAssetInvalid => new("release_asset_invalid", "Release assets must be unique MSI, ZIP, SHA-256, SHA256SUMS.txt, or PowerShell files under the repository root."),
        GitHubError.ReleaseAssetNotFound => new("release_asset_not_found", "A release asset file was not found."),
        GitHubError.ReleaseAssetAlreadyExists => new("release_asset_already_exists", "A release asset with the same name already exists."),
        GitHubError.ReleaseUploadFailed => new("release_upload_failed", "A release asset could not be uploaded; the release remains a draft."),
        GitHubError.NetworkError => new("network_error", "Network error occurred while calling GitHub."),
        GitHubError.Timeout => new("timeout", "GitHub API call timed out."),
        _ => new("github_api_error", "GitHub operation failed."),
    };

    private static GithubieToolError ApplyGitHubContract(string operation, GitHubError source, GithubieToolError error)
    {
        if (operation is "branch_protection_get" or "branch_protection_update" or "branch_protection_delete"
            or "github_branch_protection_get" or "github_branch_protection_update" or "github_branch_protection_delete")
        {
            return source switch
            {
                GitHubError.AuthenticationFailed => error with { CommonCode = GithubieCommonErrorCode.AuthenticationRequired, Outcome = GithubieOperationOutcome.NotExecuted, SuggestedAction = GithubieSuggestedAction.ConfigureAuthentication },
                GitHubError.PermissionDenied or GitHubError.TokenScopeMissing => new("branch_protection_access_denied", "GitHub denied access; verify Administration permission and plan availability.")
                { CommonCode = GithubieCommonErrorCode.ProviderError, Outcome = GithubieOperationOutcome.NotExecuted, SuggestedAction = GithubieSuggestedAction.VerifyPermissions },
                _ => error,
            };
        }
        if (operation is not ("pr_merge" or "github_pr_merge")) return error;
        return source switch
        {
            GitHubError.AuthenticationFailed => error with { CommonCode = GithubieCommonErrorCode.AuthenticationRequired, Outcome = GithubieOperationOutcome.NotExecuted, SuggestedAction = GithubieSuggestedAction.ConfigureAuthentication },
            GitHubError.PermissionDenied or GitHubError.TokenScopeMissing => error with { CommonCode = GithubieCommonErrorCode.PermissionDenied, Outcome = GithubieOperationOutcome.NotExecuted, SuggestedAction = GithubieSuggestedAction.VerifyPermissions },
            GitHubError.PullRequestRouteNotAllowed or GitHubError.PullRequestNotOpen or GitHubError.PullRequestBlocked or GitHubError.PullRequestMergeRejected => error with { CommonCode = GithubieCommonErrorCode.PolicyRejected, Outcome = GithubieOperationOutcome.NotExecuted, SuggestedAction = GithubieSuggestedAction.InspectPolicy },
            GitHubError.InvalidResponse or GitHubError.PullRequestNotFound or GitHubError.PullRequestNotMergeable or GitHubError.MergeabilityCalculating or GitHubError.MergeabilityUnknownRetryable => error with { Outcome = GithubieOperationOutcome.NotExecuted, SuggestedAction = GithubieSuggestedAction.CheckStatus },
            _ => error,
        };
    }

    private static GithubieToolError BranchProtectionPreflight(string code, string message, string commonCode, string action) =>
        new(code, message) { CommonCode = commonCode, Outcome = GithubieOperationOutcome.NotExecuted, Retryable = false, SuggestedAction = action };

    private static GithubieToolError MergePreflight(string code, string message,
        string commonCode = GithubieCommonErrorCode.ProviderError) => new(code, message)
    {
        CommonCode = commonCode,
        Outcome = GithubieOperationOutcome.NotExecuted,
        Retryable = false,
        SuggestedAction = GithubieSuggestedAction.CheckStatus,
    };
}
