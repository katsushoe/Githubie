namespace Githubie.Application.GitHub;

public sealed record GitHubRepositoryInfo(string Owner, string Repo, string DefaultBranch, string? Description);

/// <summary>GitHub上のRepository Topics（About欄の分類ラベル）です。</summary>
public sealed record GitHubRepositoryTopics(string Owner, string Repo, IReadOnlyList<string> Topics);

/// <summary>GitHub上に新規作成したRepositoryです。</summary>
public sealed record GitHubCreatedRepository(string Owner, string Repo, bool Private, string HtmlUrl, string CloneUrl);

/// <summary>GitHub上へ作成するRepositoryの指定です。`ForOrganization`がtrueならOrganization配下に作成します。</summary>
public sealed record GitHubRepositoryCreate(string Owner, string Name, bool Private, string? Description, bool ForOrganization);

public sealed record GitHubWorkflowRunInfo(
    long Id,
    string Workflow,
    string Ref,
    string HeadSha,
    string Event,
    string Status,
    string? Conclusion,
    string Actor,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Url);

public sealed record GitHubWorkflowDispatchRequest(string Workflow, string Ref, IReadOnlyDictionary<string, string> Inputs);

public sealed record GitHubWorkflowDispatchInfo(
    string Workflow, string Ref, DateTimeOffset DispatchedAt, GitHubWorkflowRunInfo Run);

public sealed record GitHubBranchInfo(string Name, string HeadSha, bool Protected);

public sealed record GitHubProviderCapabilities(
    bool ProviderCapabilities,
    bool BranchList,
    bool BranchCreate,
    bool BranchDelete,
    bool TagCreate,
    bool TagDelete,
    bool TagPush,
    bool RepositoryDiff,
    bool RepositoryCommit,
    bool RepositoryCreate,
    bool BranchSwitch = false,
    bool RepositoryStashPush = false,
    bool RepositoryStashList = false,
    bool RepositoryStashApply = false,
    bool RepositoryStashDrop = false,
    bool RepositoryCommitSelected = false,
    bool RepositorySettingsRead = false,
    bool RepositorySettingsUpdate = false,
    bool LocalBranchCreate = false,
    bool PrCreate = false,
    bool PrGet = false,
    bool PrMerge = false,
    bool BranchProtectionRead = false,
    bool BranchProtectionWrite = false)
{
    /// <summary>Moyai Consumer Contractの`integration_mode`と`direct_connection`です。</summary>
    public GitHubProviderAuthentication? Authentication { get; init; }

    /// <summary>Repository Provider Contract「Gitリモートの解決」への対応表明です。</summary>
    /// <summary>`github_repository_merge`（現在branchへのローカルmerge、pushなし）への対応表明です。</summary>
    public bool RepositoryMerge { get; init; }

    public bool PullRequestPublishCreate { get; init; }
    public bool PullRequestPublishStatus { get; init; }

    /// <summary>`github_repository_topics_get`／`github_repository_topics_update`への対応表明です。</summary>
    public bool RepositoryTopics { get; init; }

    /// <summary>
    /// 問い合わせたRepository IDがGithubieに登録済みかを示します。未登録でも形式の正しいIDなら、
    /// `github_repository_create`の前に確認できるよう、ホスト全体の機能一覧を返してfalseにします。
    /// </summary>
    public bool? RepositoryRegistered { get; init; }

    public GitHubRemoteResolution RemoteResolution { get; init; } = GitHubRemoteResolution.RepositoryUrl;
}

/// <summary>`integration_mode`は`standalone`／`moyai`、`direct_connection`は`read_only`／`unrestricted`です。</summary>
public sealed record GitHubProviderAuthentication(string IntegrationMode, string DirectConnection)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public GitHubOwnerAuthentication? OwnerAuthentication { get; init; }
}

/// <summary>所有ユーザー認証の契約を一般的な操作能力と区別して通知します。</summary>
public sealed record GitHubOwnerAuthentication(
    int Version, string Mode, string Transport, string Principal,
    bool AssertionRequired, bool ProjectBindingRequired, bool LegacyTokenRequired,
    string CredentialHeader, string GenerationHeader, IReadOnlyList<string> Operations);

/// <summary>Moyai Repository Provider Contract「Gitリモートの解決」への対応表明です。</summary>
public sealed record GitHubRemoteResolution(int Version, string Mode)
{
    public static GitHubRemoteResolution RepositoryUrl { get; } = new(1, "repository_url");
}

public sealed record GitHubTagInfo(string Name, string TargetCommitSha, string? Message, string? Tagger, DateTimeOffset? Date);

public sealed record GitHubTagCreate(string Tag, string TargetCommitSha, string? Message);

public enum GitHubPullRequestState
{
    Open,
    Closed,
    Merged,
}

public sealed record GitHubPullRequestInfo(
    int Number,
    string Title,
    string? Body,
    GitHubPullRequestState State,
    string Source,
    string Destination,
    string Author,
    string? MergeCommitSha,
    bool? Mergeable,
    DateTimeOffset Created,
    DateTimeOffset Updated,
    string Url,
    string MergeabilityStatus = GitHubMergeabilityStatus.UnknownRetryable,
    int? RetryAfterSeconds = null,
    string? SourceCommitSha = null,
    bool? Draft = null,
    string? HeadRepository = null, string? BaseRepository = null);

/// <summary>Pull Requestのマージ可能性を表す安定した外部状態名です。</summary>
public static class GitHubMergeabilityStatus
{
    public const string CalculatingRetryable = "calculating_retryable";
    public const string Mergeable = "mergeable";
    public const string Conflicting = "conflicting";
    public const string Blocked = "blocked";
    public const string UnknownRetryable = "unknown_retryable";
}

public sealed record GitHubPullRequestCreate(string Title, string? Description, bool Draft, string? SourceBranch = null, string? DestinationBranch = null);

public enum GitHubMergeMethod
{
    Merge,
    Squash,
    Rebase,
}

public sealed record GitHubPullRequestMerge(
    int Number, GitHubMergeMethod? MergeMethod, string? CommitMessage, string? ExpectedSourceCommitSha = null)
{
    /// <summary>所有ユーザーまたはMoyai契約の呼出しでは承認対象SHAを必須にします。</summary>
    public bool RequireExpectedSourceCommit { get; init; }
}

public sealed record GitHubPullRequestComment(
    long Id,
    string Body,
    string Author,
    DateTimeOffset Created,
    DateTimeOffset Updated,
    string Url);

public enum GitHubPullRequestReviewAction
{
    Approve,
    RequestChanges,
}

public sealed record GitHubPullRequestReview(
    long Id,
    string? Body,
    string Author,
    string State,
    DateTimeOffset Submitted,
    string CommitSha,
    string Url);

public sealed record GitHubPullRequestDiff(string Diff, int FilesChanged, int Additions, int Deletions);

public enum GitHubIssueState
{
    Open,
    Closed,
}

public sealed record GitHubIssueInfo(
    int Number,
    string Title,
    string? Body,
    GitHubIssueState State,
    string Author,
    IReadOnlyList<string> Labels,
    IReadOnlyList<string> Assignees,
    int Comments,
    bool Locked,
    DateTimeOffset Created,
    DateTimeOffset Updated,
    string Url);

public sealed record GitHubReleaseCreate(
    string Tag,
    string Name,
    string? Body,
    bool Draft,
    bool Prerelease,
    IReadOnlyList<string> Assets);

/// <summary>Release更新内容。<paramref name="TagName"/>を指定すると、既存Releaseをその既存Tagへ付け直します。</summary>
public sealed record GitHubReleaseUpdate(string? Name, string? Body, bool? Draft, bool? Prerelease, string? TagName = null);

public sealed record GitHubReleaseAssetUpload(long ReleaseId, IReadOnlyList<string> Assets, bool ReplaceExisting);

public sealed record GitHubReleaseAssetInfo(string Name, long Size, string DownloadUrl, long Id = 0);

public sealed record GitHubReleaseInfo(
    long Id,
    string Tag,
    string Name,
    bool Draft,
    bool Prerelease,
    string Url,
    IReadOnlyList<GitHubReleaseAssetInfo> Assets);
