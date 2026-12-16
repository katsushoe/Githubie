using FluentAssertions;
using Githubie.Application.Git;
using Githubie.Application.GitHub;
using Githubie.Application.Repositories;
using Xunit;

namespace Githubie.Server.Tests;

/// <summary>
/// GitGatewayError / GitHubError の全列挙値が、意図した固定コードへマッピングされることを
/// 網羅的に固定するテストです。実データ検証で発見したマッピング漏れ(branch_not_found /
/// tag_not_found / branch_not_found)の再発防止として、新しいエラーコードを追加した際は本テストの期待値も
/// 更新してください。
/// </summary>
public sealed class GithubieToolResultMapperTests
{
    [Fact]
    public void LocalCommit_UnknownPublicationResult_RequiresInspectionWithoutRetry()
    {
        var result = GithubieToolResultMapper.Map("repository_commit", "fixture",
            GitGatewayResult<GitRepositoryCommit>.Failure(GitGatewayError.CommitResultUnknown));
        result.Ok.Should().BeFalse();
        result.Error!.Outcome.Should().Be("unknown");
        result.Error.Retryable.Should().BeFalse();
        result.Error.SuggestedAction.Should().Be("check_status");
    }

    [Fact]
    public void LocalCommit_Success_ExposesRecordedBranchAndShaInWireJson()
    {
        var result = GithubieToolResultMapper.Map("repository_commit_selected", "fixture",
            GitGatewayResult<GitRepositoryCommit>.Success(new("1111111111111111111111111111111111111111", "main")));
        var json = System.Text.Json.JsonSerializer.Serialize(result,
            new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower });
        using var parsed = System.Text.Json.JsonDocument.Parse(json);
        parsed.RootElement.GetProperty("data").GetProperty("branch").GetString().Should().Be("main");
        parsed.RootElement.GetProperty("data").GetProperty("commit_sha").GetString().Should().Be("1111111111111111111111111111111111111111");
    }

    private static readonly IReadOnlyDictionary<GitGatewayError, string> ExpectedGitGatewayCodes = new Dictionary<GitGatewayError, string>
    {
        [GitGatewayError.RepositoryNotFound] = "repository_not_found",
        [GitGatewayError.RepositoryNotAllowed] = "repository_not_allowed",
        [GitGatewayError.LocalRootNotFound] = "local_root_not_found",
        [GitGatewayError.GitMetadataNotFound] = "git_metadata_not_found",
        [GitGatewayError.ReparsePointDetected] = "reparse_point_detected",
        [GitGatewayError.RemoteMismatch] = "provider_remote_mismatch",
        [GitGatewayError.RemoteHttpsRequired] = "provider_remote_not_found",
        [GitGatewayError.RemoteNotFound] = "provider_remote_not_found",
        [GitGatewayError.RemoteAmbiguous] = "provider_remote_ambiguous",
        [GitGatewayError.GitNotFound] = "git_not_found",
        [GitGatewayError.GitFailed] = "git_failed",
        [GitGatewayError.GitTimedOut] = "timeout",
        [GitGatewayError.GitCancelled] = "git_failed",
        [GitGatewayError.NetworkError] = "network_error",
        [GitGatewayError.RemoteUnavailable] = "remote_unavailable",
        [GitGatewayError.AuthenticationFailed] = "authentication_failed",
        [GitGatewayError.WorkingTreeDirty] = "working_tree_dirty",
        [GitGatewayError.UnresolvedConflicts] = "unresolved_conflicts",
        [GitGatewayError.NothingToCommit] = "nothing_to_commit",
        [GitGatewayError.InvalidSelectedCommitPatch] = "selected_commit_patch_invalid",
        [GitGatewayError.StagedChangesPresent] = "staged_changes_present",
        [GitGatewayError.ExpectedHeadMismatch] = "expected_head_mismatch",
        [GitGatewayError.DetachedHead] = "detached_head",
        [GitGatewayError.CurrentBranchChanged] = "current_branch_changed",
        [GitGatewayError.RepositoryBusy] = "repository_busy",
        [GitGatewayError.CommitResultUnknown] = "commit_result_unknown",
        [GitGatewayError.CommitInProgress] = "commit_in_progress",
        [GitGatewayError.InvalidStashPath] = "stash_path_invalid",
        [GitGatewayError.InvalidStashReference] = "stash_reference_invalid",
        [GitGatewayError.InvalidStashMessage] = "stash_message_invalid",
        [GitGatewayError.NothingToStash] = "nothing_to_stash",
        [GitGatewayError.AuthorIdentityMissing] = "author_identity_missing",
        [GitGatewayError.BranchNotAllowed] = "branch_not_allowed",
        [GitGatewayError.BranchNotFound] = "branch_not_found",
        [GitGatewayError.BranchSourceNotFound] = "branch_source_not_found",
        [GitGatewayError.LocalBranchAlreadyExists] = "local_branch_already_exists",
        [GitGatewayError.ProtectedBranch] = "protected_branch",
        [GitGatewayError.NothingToPush] = "nothing_to_push",
        [GitGatewayError.NonFastForward] = "non_fast_forward",
        [GitGatewayError.InvalidRef] = "invalid_ref",
        [GitGatewayError.DuplicateRef] = "duplicate_ref",
        [GitGatewayError.LeaseConflict] = "lease_conflict",
        [GitGatewayError.AtomicNotSupported] = "atomic_not_supported",
        [GitGatewayError.BranchProtectionDenied] = "branch_protection_denied",
        [GitGatewayError.TokenPermissionDenied] = "token_permission_denied",
        [GitGatewayError.WorkflowPermissionDenied] = "workflow_permission_denied",
        [GitGatewayError.ApprovalDenied] = "approval_denied",
        [GitGatewayError.ApprovalTimedOut] = "approval_timed_out",
        [GitGatewayError.ApprovalUnavailable] = "approval_unavailable",
        [GitGatewayError.PermissionDenied] = "permission_denied",
        [GitGatewayError.InvalidMergeRequest] = "merge_request_invalid",
        [GitGatewayError.MergeSourceNotFound] = "merge_source_not_found",
        [GitGatewayError.ExpectedSourceMismatch] = "expected_source_mismatch",
        [GitGatewayError.NothingToMerge] = "nothing_to_merge",
        [GitGatewayError.FastForwardNotPossible] = "fast_forward_not_possible",
        [GitGatewayError.MergeConflict] = "merge_conflict",
        [GitGatewayError.MergeResolutionInvalid] = "merge_resolution_invalid",
    };

    [Fact]
    public void Merge_Conflict_ExposesConflictedPathsAsCandidates_AndIsNotExecuted()
    {
        var result = GithubieToolResultMapper.Map("repository_merge", "fixture",
            GitGatewayResult<GitRepositoryMergeInfo>.Failure(GitGatewayError.MergeConflict) with { Candidates = ["README.ja.md", "README.md"] });
        result.Ok.Should().BeFalse();
        result.Error!.Code.Should().Be("merge_conflict");
        result.Error.Candidates.Should().Equal("README.ja.md", "README.md");
        result.Error.Outcome.Should().Be("not_executed");
        result.Error.CommonCode.Should().Be("CONFLICT");
        var json = System.Text.Json.JsonSerializer.Serialize(result,
            new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower });
        json.Should().Contain("\"candidates\":[\"README.ja.md\",\"README.md\"]");
    }

    [Fact]
    public void Merge_Success_ExposesBranchCommitAndParentsInWireJson()
    {
        var result = GithubieToolResultMapper.Map("repository_merge", "fixture",
            GitGatewayResult<GitRepositoryMergeInfo>.Success(new("develop", new string('c', 40), [new string('a', 40), new string('b', 40)],
                false, new string('a', 40), new string('b', 40), [])));
        var json = System.Text.Json.JsonSerializer.Serialize(result,
            new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower });
        using var parsed = System.Text.Json.JsonDocument.Parse(json);
        var data = parsed.RootElement.GetProperty("data");
        data.GetProperty("branch").GetString().Should().Be("develop");
        data.GetProperty("commit_sha").GetString().Should().Be(new string('c', 40));
        data.GetProperty("parents").GetArrayLength().Should().Be(2);
        data.GetProperty("fast_forward").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public void RepositoryTopicsInvalid_IsNotExecutedAndKeepsDiagnostic()
    {
        var result = GithubieToolResultMapper.Map("repository_topics_update", "sample",
            GitHubResult<GitHubRepositoryTopics>.Failure(GitHubError.RepositoryTopicsInvalid, "Topic at index 1 is a duplicate."));
        result.Error!.Code.Should().Be("repository_topics_invalid");
        result.Error.Outcome.Should().Be("not_executed");
        result.Error.Diagnostic.Should().Contain("index 1");
    }

    private static readonly IReadOnlyDictionary<GitHubError, string> ExpectedGitHubCodes = new Dictionary<GitHubError, string>
    {
        [GitHubError.RepositoryNotFound] = "repository_not_found",
        [GitHubError.RepositoryAlreadyExists] = "repository_already_exists",
        [GitHubError.RepositoryDescriptionInvalid] = "repository_description_invalid",
        [GitHubError.RepositoryTopicsInvalid] = "repository_topics_invalid",
        [GitHubError.BranchSourceInvalid] = "branch_source_invalid",
        [GitHubError.BranchSourceNotFound] = "branch_source_not_found",
        [GitHubError.WorkflowNotAllowed] = "workflow_not_allowed",
        [GitHubError.WorkflowRefNotAllowed] = "workflow_ref_not_allowed",
        [GitHubError.WorkflowInputInvalid] = "workflow_input_invalid",
        [GitHubError.WorkflowConcurrencyLimit] = "workflow_concurrency_limit",
        [GitHubError.WorkflowRunNotFound] = "workflow_run_not_found",
        [GitHubError.WorkflowRunCorrelationFailed] = "workflow_run_correlation_failed",
        [GitHubError.BranchNotFound] = "branch_not_found",
        [GitHubError.BranchAlreadyExists] = "branch_already_exists",
        [GitHubError.BranchNotAllowed] = "branch_not_allowed",
        [GitHubError.ProtectedBranch] = "protected_branch",
        [GitHubError.BranchProtectionResultUnknown] = "branch_protection_result_unknown",
        [GitHubError.BranchProtectionNotFoundOrInaccessible] = "branch_protection_not_found_or_inaccessible",
        [GitHubError.BranchProtectionInvalidInput] = "branch_protection_invalid_input",
        [GitHubError.BranchProtectionUnsupportedPolicy] = "branch_protection_unsupported_policy",
        [GitHubError.BranchProtectionChanged] = "branch_protection_changed",
        [GitHubError.BranchProtectionApprovalDenied] = "branch_protection_approval_denied",
        [GitHubError.BranchProtectionApprovalTimedOut] = "branch_protection_approval_timed_out",
        [GitHubError.BranchProtectionApprovalUnavailable] = "branch_protection_approval_unavailable",
        [GitHubError.AuthenticationFailed] = "authentication_failed",
        [GitHubError.PermissionDenied] = "permission_denied",
        [GitHubError.TokenScopeMissing] = "token_scope_missing",
        [GitHubError.ApiError] = "github_api_error",
        [GitHubError.RateLimited] = "rate_limited",
        [GitHubError.SecondaryRateLimited] = "secondary_rate_limited",
        [GitHubError.InvalidResponse] = "github_api_error",
        [GitHubError.PullRequestNotFound] = "pull_request_not_found",
        [GitHubError.PullRequestNotOpen] = "pull_request_not_open",
        [GitHubError.PullRequestNotMergeable] = "pull_request_not_mergeable",
        [GitHubError.MergeabilityCalculating] = "mergeability_calculating",
        [GitHubError.MergeabilityUnknownRetryable] = "mergeability_unknown",
        [GitHubError.PullRequestBlocked] = "pull_request_blocked",
        [GitHubError.PullRequestMergeRejected] = "pull_request_merge_rejected",
        [GitHubError.PullRequestRouteNotAllowed] = "pull_request_route_not_allowed",
        [GitHubError.PullRequestStateNotAllowed] = "pull_request_state_not_allowed",
        [GitHubError.PullRequestCommentInvalid] = "pull_request_comment_invalid",
        [GitHubError.PullRequestReviewInvalid] = "pull_request_review_invalid",
        [GitHubError.PullRequestNumberInvalid] = "pull_request_number_invalid",
        [GitHubError.PullRequestMergeMethodInvalid] = "merge_strategy_invalid",
        [GitHubError.PullRequestMergeMessageInvalid] = "merge_message_invalid",
        [GitHubError.ExpectedSourceCommitRequired] = "expected_source_commit_required",
        [GitHubError.ExpectedSourceCommitInvalid] = "expected_source_commit_invalid",
        [GitHubError.ExpectedSourceCommitMismatch] = "expected_source_commit_mismatch",
        [GitHubError.PullRequestDraft] = "pull_request_draft",
        [GitHubError.PullRequestMergeResultUnknown] = "pr_merge_result_unknown",
        [GitHubError.IssueNotFound] = "issue_not_found",
        [GitHubError.TagNotFound] = "tag_not_found",
        [GitHubError.TagInvalid] = "tag_invalid",
        [GitHubError.TagAlreadyExists] = "tag_already_exists",
        [GitHubError.TagTargetNotAllowed] = "tag_target_not_allowed",
        [GitHubError.TagSourceInvalid] = "tag_source_invalid",
        [GitHubError.TagSourceNotFound] = "tag_source_not_found",
        [GitHubError.TagDeleteFailed] = "tag_delete_failed",
        [GitHubError.TagInUseByRelease] = "tag_in_use_by_release",
        [GitHubError.ReleaseAlreadyExists] = "release_already_exists",
        [GitHubError.ReleaseNotFound] = "release_not_found",
        [GitHubError.ReleaseTagMismatch] = "release_tag_mismatch",
        [GitHubError.ReleaseNotDraft] = "release_not_draft",
        [GitHubError.ReleaseAssetInvalid] = "release_asset_invalid",
        [GitHubError.ReleaseAssetNotFound] = "release_asset_not_found",
        [GitHubError.ReleaseAssetAlreadyExists] = "release_asset_already_exists",
        [GitHubError.ReleaseUploadFailed] = "release_upload_failed",
        [GitHubError.NetworkError] = "network_error",
        [GitHubError.Timeout] = "timeout",
    };

    [Fact]
    public void ExpectedGitGatewayCodes_CoversEveryEnumValue()
    {
        // 列挙値が追加されたのにこのテストの期待値表を更新し忘れた場合に検出する。
        var allValues = Enum.GetValues<GitGatewayError>();
        ExpectedGitGatewayCodes.Keys.Should().BeEquivalentTo(allValues);
    }

    [Fact]
    public void ExpectedGitHubCodes_CoversEveryEnumValue()
    {
        var allValues = Enum.GetValues<GitHubError>();
        ExpectedGitHubCodes.Keys.Should().BeEquivalentTo(allValues);
    }

    [Theory]
    [MemberData(nameof(GitGatewayErrorValues))]
    public void Map_GitGatewayError_ProducesExpectedCode(GitGatewayError error)
    {
        var result = GitGatewayResult<Application.Git.Unit>.Failure(error);

        var mapped = GithubieToolResultMapper.Map("op", "repo", result);

        mapped.Ok.Should().BeFalse();
        mapped.Error!.Code.Should().Be(ExpectedGitGatewayCodes[error]);
    }

    [Theory]
    [MemberData(nameof(GitHubErrorValues))]
    public void Map_GitHubError_ProducesExpectedCode(GitHubError error)
    {
        var result = GitHubResult<string>.Failure(error);

        var mapped = GithubieToolResultMapper.Map("op", "repo", result);

        mapped.Ok.Should().BeFalse();
        mapped.Error!.Code.Should().Be(ExpectedGitHubCodes[error]);
    }

    [Fact]
    public void Map_MergeRejected_IsNotRetryableAndCarriesGitHubReasonAndCorrelationId()
    {
        var mapped = GithubieToolResultMapper.Map(
            "github_pr_merge",
            "repo",
            GitHubResult<string>.Failure(GitHubError.PullRequestMergeRejected, "GitHub HTTP 405: Merge commits are not allowed.", 405)
                with { CorrelationId = "abc123" });

        mapped.Error!.Code.Should().Be("pull_request_merge_rejected");
        mapped.Error.Retryable.Should().BeFalse();
        mapped.Error.CommonCode.Should().Be(GithubieCommonErrorCode.PolicyRejected);
        mapped.Error.Diagnostic.Should().Be("GitHub HTTP 405: Merge commits are not allowed.");
        mapped.Error.Provider.Diagnostic.Should().Be("GitHub HTTP 405: Merge commits are not allowed.");
        mapped.Error.CorrelationId.Should().Be("abc123");
    }

    [Theory]
    [InlineData(RepositoryRegistrationError.GitHubRepositoryAlreadyExists, "repository_already_exists", "CONFLICT")]
    [InlineData(RepositoryRegistrationError.GitHubPermissionDenied, "permission_denied", "PERMISSION_DENIED")]
    [InlineData(RepositoryRegistrationError.ApprovalDenied, "approval_denied", "PROVIDER_ERROR")]
    [InlineData(RepositoryRegistrationError.RemoteAlreadyConfigured, "remote_already_configured", "PROVIDER_ERROR")]
    [InlineData(RepositoryRegistrationError.TokenUnavailable, "token_unavailable", "PROVIDER_ERROR")]
    public void Map_RepositoryCreateError_ProducesDistinctCodeAndKeepsDiagnostic(
        RepositoryRegistrationError error, string code, string commonCode)
    {
        var mapped = GithubieToolResultMapper.Map(
            "repository_create", "newrepo", RepositoryCreateResult.Failure(error, "GitHub HTTP 422: reason"));

        mapped.Ok.Should().BeFalse();
        mapped.Error!.Code.Should().Be(code);
        mapped.Error.CommonCode.Should().Be(commonCode);
        mapped.Error.Retryable.Should().BeFalse();
        mapped.Error.Diagnostic.Should().Be("GitHub HTTP 422: reason");
    }

    [Fact]
    public void Map_MergeabilityCalculating_ProducesRetryableStatusAndDelay()
    {
        var mapped = GithubieToolResultMapper.Map(
            "github_pr_merge", "repo", GitHubResult<string>.Failure(GitHubError.MergeabilityCalculating));

        mapped.Error!.Code.Should().Be("mergeability_calculating");
        mapped.Error.Status.Should().Be(GitHubMergeabilityStatus.CalculatingRetryable);
        mapped.Error.Retryable.Should().BeTrue();
        mapped.Error.RetryAfterSeconds.Should().Be(2);
    }

    [Fact]
    public void Map_SshRemote_ReportsContractCodeAndProviderDetail()
    {
        var mapped = GithubieToolResultMapper.Map(
            "push", "repo", GitGatewayResult<Unit>.Failure(GitGatewayError.RemoteHttpsRequired));

        mapped.Error!.Code.Should().Be("provider_remote_not_found");
        mapped.Error.Provider.Code.Should().Be("remote_https_required");
    }

    [Fact]
    public void Map_RegistrationSshRemote_ProducesHttpsRequiredCode()
    {
        var result = RepositoryRegistrationResult.Failure(RepositoryRegistrationError.RemoteHttpsRequired);

        var mapped = GithubieToolResultMapper.Map("register", "repo", result);

        mapped.Error!.Code.Should().Be("remote_https_required");
    }

    [Fact]
    public void Map_UnclassifiedGitFailure_ContainsDiagnosticContract()
    {
        var result = GitGatewayResult<Application.Git.Unit>.Failure(
            GitGatewayError.GitFailed,
            "fatal: remote rejected the update",
            128) with
        {
            CorrelationId = "0123456789abcdef0123456789abcdef",
        };

        var mapped = GithubieToolResultMapper.Map("fetch", "repo", result);

        mapped.Error!.Summary.Should().NotBeNullOrWhiteSpace();
        mapped.Error.SuggestedAction.Should().NotBeNullOrWhiteSpace();
        mapped.Error.CorrelationId.Should().Be(result.CorrelationId);
        mapped.Error.Retryable.Should().BeFalse();
        mapped.Error.Diagnostic.Should().Be(result.Diagnostic);
        mapped.Error.ExitCode.Should().Be(result.ExitCode);
        mapped.Error.Provider.Code.Should().Be("git_failed");
        mapped.Error.Provider.Diagnostic.Should().Be(result.Diagnostic);
        mapped.Error.Provider.ExitCode.Should().Be(result.ExitCode);
    }

    [Theory]
    [InlineData(GitGatewayError.AuthenticationFailed, "AUTHENTICATION_REQUIRED", "not_executed", false, "configure_authentication")]
    [InlineData(GitGatewayError.PermissionDenied, "PERMISSION_DENIED", "failed", false, "verify_permissions")]
    [InlineData(GitGatewayError.BranchProtectionDenied, "POLICY_REJECTED", "failed", false, "inspect_policy")]
    [InlineData(GitGatewayError.NonFastForward, "CONFLICT", "failed", false, "fetch_and_reconcile")]
    [InlineData(GitGatewayError.NetworkError, "RESULT_UNKNOWN", "unknown", false, "check_status")]
    [InlineData(GitGatewayError.GitTimedOut, "RESULT_UNKNOWN", "unknown", false, "check_status")]
    [InlineData(GitGatewayError.GitFailed, "RESULT_UNKNOWN", "unknown", false, "check_status")]
    public void Map_PushFailure_ProducesDeterministicProviderContract(GitGatewayError source, string commonCode, string outcome, bool retryable, string suggestedAction)
    {
        var result = GitGatewayResult<Application.Git.Unit>.Failure(source, "safe diagnostic", 128) with
        {
            CorrelationId = "0123456789abcdef0123456789abcdef",
        };

        var mapped = GithubieToolResultMapper.Map("github_push", "repo", result);

        mapped.Error!.CommonCode.Should().Be(commonCode);
        mapped.Error.Outcome.Should().Be(outcome);
        mapped.Error.Retryable.Should().Be(retryable);
        mapped.Error.SuggestedAction.Should().Be(suggestedAction);
        mapped.Error.CorrelationId.Should().Be(result.CorrelationId);
        mapped.Error.Provider.Name.Should().Be("Githubie");
        mapped.Error.Provider.Code.Should().Be(ExpectedGitGatewayCodes[source]);
        mapped.Error.Provider.Recommendation.Should().Be(mapped.Error.Recommendation);
    }

    public static IEnumerable<object[]> GitGatewayErrorValues() =>
        Enum.GetValues<GitGatewayError>().Select(v => new object[] { v });

    public static IEnumerable<object[]> GitHubErrorValues() =>
        Enum.GetValues<GitHubError>().Select(v => new object[] { v });
}
