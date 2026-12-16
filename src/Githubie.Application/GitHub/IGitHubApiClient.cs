namespace Githubie.Application.GitHub;

/// <summary>
/// GitHub REST APIへの直接アクセスを行うInfrastructure境界のポートです。
/// `owner`/`repo`はGithubie内部で解決済みの値のみが渡されます。`repositoryId`は認証Token解決の鍵として使います。
/// </summary>
public interface IGitHubApiClient
{
    Task<GitHubResult<GitHubRepositoryInfo>> GetRepositoryAsync(string repositoryId, string owner, string repo, CancellationToken cancellationToken);

    /// <summary>`repositoryId`のTokenで認証されたGitHubユーザーのloginを取得します。</summary>
    Task<GitHubResult<string>> GetAuthenticatedUserLoginAsync(string repositoryId, CancellationToken cancellationToken);

    /// <summary>GitHub上にRepositoryを新規作成します。同名が既にある場合は`RepositoryAlreadyExists`を返します。</summary>
    Task<GitHubResult<GitHubCreatedRepository>> CreateRepositoryAsync(
        string repositoryId, GitHubRepositoryCreate request, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubRepositoryInfo>> UpdateRepositoryDescriptionAsync(
        string repositoryId, string owner, string repo, string description, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubRepositoryTopics>> GetRepositoryTopicsAsync(
        string repositoryId, string owner, string repo, CancellationToken cancellationToken);

    /// <summary>Topicsを指定した一覧で丸ごと置き換えます。空の一覧は全削除です。</summary>
    Task<GitHubResult<GitHubRepositoryTopics>> ReplaceRepositoryTopicsAsync(
        string repositoryId, string owner, string repo, IReadOnlyList<string> topics, CancellationToken cancellationToken);

    Task<GitHubResult<bool>> DispatchWorkflowAsync(
        string repositoryId, string owner, string repo, GitHubWorkflowDispatchRequest request, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubWorkflowRunInfo>> GetWorkflowRunAsync(
        string repositoryId, string owner, string repo, long runId, CancellationToken cancellationToken);

    Task<GitHubResult<IReadOnlyList<GitHubWorkflowRunInfo>>> ListWorkflowRunsAsync(
        string repositoryId, string owner, string repo, string? workflow, string? branch,
        string? eventName, string? status, int limit, CancellationToken cancellationToken);

    Task<GitHubResult<IReadOnlyList<GitHubBranchInfo>>> ListBranchesAsync(string repositoryId, string owner, string repo, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubBranchInfo>> GetBranchAsync(string repositoryId, string owner, string repo, string branch, CancellationToken cancellationToken);

    /// <summary>明示された完全なコミットSHAの存在を確認します。</summary>
    Task<GitHubResult<string>> GetCommitShaAsync(string repositoryId, string owner, string repo, string sha, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubBranchInfo>> CreateBranchAsync(
        string repositoryId, string owner, string repo, string branch, string sourceSha, CancellationToken cancellationToken);

    Task<GitHubResult<bool>> DeleteBranchAsync(
        string repositoryId, string owner, string repo, string branch, CancellationToken cancellationToken);

    Task<GitHubResult<IReadOnlyList<GitHubPullRequestInfo>>> ListPullRequestsAsync(
        string repositoryId, string owner, string repo, GitHubPullRequestState? state, string? source, string? destination, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubPullRequestInfo>> GetPullRequestAsync(string repositoryId, string owner, string repo, int number, CancellationToken cancellationToken);

    Task<GitHubResult<IReadOnlyList<GitHubIssueInfo>>> ListIssuesAsync(
        string repositoryId, string owner, string repo, GitHubIssueState? state, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubIssueInfo>> GetIssueAsync(
        string repositoryId, string owner, string repo, int number, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubPullRequestDiff>> GetPullRequestDiffAsync(string repositoryId, string owner, string repo, int number, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubPullRequestInfo>> CreatePullRequestAsync(
        string repositoryId, string owner, string repo, string source, string destination, GitHubPullRequestCreate request, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubPullRequestInfo>> MergePullRequestAsync(
        string repositoryId, string owner, string repo, GitHubPullRequestMerge request, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubPullRequestInfo>> UpdatePullRequestStateAsync(
        string repositoryId, string owner, string repo, int number, GitHubPullRequestState state, CancellationToken cancellationToken);

    Task<GitHubResult<IReadOnlyList<GitHubPullRequestComment>>> ListPullRequestCommentsAsync(
        string repositoryId, string owner, string repo, int number, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubPullRequestComment>> CreatePullRequestCommentAsync(
        string repositoryId, string owner, string repo, int number, string body, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubPullRequestReview>> CreatePullRequestReviewAsync(
        string repositoryId, string owner, string repo, int number, GitHubPullRequestReviewAction action,
        string? body, CancellationToken cancellationToken);

    Task<GitHubResult<IReadOnlyList<GitHubTagInfo>>> ListTagsAsync(string repositoryId, string owner, string repo, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubTagInfo>> GetTagAsync(string repositoryId, string owner, string repo, string tag, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubTagInfo>> CreateTagAsync(string repositoryId, string owner, string repo, GitHubTagCreate request, CancellationToken cancellationToken);

    Task<GitHubResult<bool>> DeleteTagAsync(string repositoryId, string owner, string repo, string tag, CancellationToken cancellationToken);

    Task<GitHubResult<IReadOnlyList<GitHubReleaseInfo>>> ListReleasesAsync(string repositoryId, string owner, string repo, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubReleaseInfo>> GetReleaseAsync(string repositoryId, string owner, string repo, string tag, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubReleaseInfo>> UpdateReleaseAsync(string repositoryId, string owner, string repo, long releaseId, GitHubReleaseUpdate request, CancellationToken cancellationToken);

    Task<GitHubResult<bool>> DeleteReleaseAsync(string repositoryId, string owner, string repo, long releaseId, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubReleaseInfo>> UploadReleaseAssetsAsync(string repositoryId, string owner, string repo, string localRoot, GitHubReleaseAssetUpload request, CancellationToken cancellationToken);

    Task<GitHubResult<GitHubReleaseInfo>> CreateReleaseAsync(
        string repositoryId,
        string owner,
        string repo,
        string localRoot,
        GitHubReleaseCreate request,
        CancellationToken cancellationToken);
}
