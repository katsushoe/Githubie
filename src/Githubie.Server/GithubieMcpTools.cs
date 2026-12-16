using System.ComponentModel;
using System.Reflection;
using System.Runtime.InteropServices;
using Githubie.Application.Configuration;
using Githubie.Application.Git;
using Githubie.Application.GitHub;
using Githubie.Application.Repositories;
using ModelContextProtocol.Server;

namespace Githubie.Server;

/// <summary>
/// Githubieが公開するMCP Toolです。Tool名には原則`github_`Prefixを付け、変更系操作は<c>Destructive = true</c>を明示します。
/// </summary>
[McpServerToolType]
public sealed class GithubieMcpTools(
    IGitGateway gitGateway,
    IGitHubRepositoryGateway gitHubGateway,
    IRepositoryRegistrationService registrationService,
    IRepositoryManagementService managementService,
    RepositoryAllowlist repositoryAllowlist,
    GithubieOptions? options = null,
    IGitHubBranchProtectionGateway? branchProtectionGateway = null,
    Githubie.Application.Publishing.IPrPublicationService? publicationService = null)
{
    [McpServerTool(Name = "list_projects", ReadOnly = true, UseStructuredContent = true)]
    [Description("Githubieに登録済みのRepository ID一覧を取得します。")]
    public GithubieToolResult<IReadOnlyList<string>> ListProjects()
    {
        var repositories = repositoryAllowlist.RepositoryIds
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return GithubieToolResult<IReadOnlyList<string>>.Success(
            "list_projects", string.Empty, repositories);
    }

    [McpServerTool(Name = "github_repository_register", Destructive = true, UseStructuredContent = true)]
    [Description("ローカルGit remoteからGitHub接続先を導出し、対話承認後にRepositoryを登録します。")]
    public async Task<GithubieToolResult<RepositoryRegistrationInfo>> RegisterRepositoryAsync(
        [Description("Githubie内部の新規Repository ID")] string repository,
        [Description("既存ローカルGit Repositoryの絶対Path")] string local_root,
        [Description("検証・使用するGit remote名。省略時はorigin")] string? remote,
        [Description("開発Branch名。省略時はdevelop")] string? develop_branch,
        [Description("主要Branch名。省略時はmain")] string? main_branch,
        [Description("Commit作成者名。メールアドレスと同時指定")] string? commit_author_name = null,
        [Description("Commit作成者メールアドレス。名前と同時指定")] string? commit_author_email = null,
        [Description("Moyai連携で使うMoyai Project UUID（Moyaiのlist_projectsのid）。指定すると承認後すぐにMoyai経由の要求を受け付ける")] Guid? moyai_project_id = null,
        CancellationToken cancellationToken = default)
    {
        var result = await registrationService.RegisterAsync(
            new RepositoryRegistrationRequest(repository, local_root, remote, develop_branch, main_branch,
                commit_author_name, commit_author_email, moyai_project_id),
            cancellationToken);
        return GithubieToolResultMapper.Map("repository_register", repository, result);
    }

    [McpServerTool(Name = "github_repository_create", Destructive = true, UseStructuredContent = true)]
    [Description("対話承認後にGitHub上へRepositoryを新規作成します。local_rootを指定すると、未設定のoriginへ作成先を設定し、そのまま登録します。")]
    public async Task<GithubieToolResult<RepositoryCreateInfo>> CreateRepositoryAsync(
        [Description("Githubie内部の新規Repository ID")] string repository,
        [Description("作成先のGitHubユーザー名またはOrganization名")] string owner,
        [Description("作成するGitHub Repository名")] string name,
        [Description("private（既定）またはpublic")] string? visibility = null,
        [Description("Repositoryの説明（任意）")] string? description = null,
        [Description("originを未設定の既存ローカルGit Repositoryの絶対Path（任意）。指定時は作成後に登録まで行う")] string? local_root = null,
        [Description("開発Branch名。省略時はdevelop")] string? develop_branch = null,
        [Description("主要Branch名。省略時はmain")] string? main_branch = null,
        [Description("Commit作成者名。メールアドレスと同時指定")] string? commit_author_name = null,
        [Description("Commit作成者メールアドレス。名前と同時指定")] string? commit_author_email = null,
        CancellationToken cancellationToken = default)
    {
        var result = await registrationService.CreateAsync(
            new RepositoryCreateRequest(repository, owner, name, visibility, description, local_root,
                develop_branch, main_branch, commit_author_name, commit_author_email),
            cancellationToken);
        return GithubieToolResultMapper.Map("repository_create", repository, result);
    }

    [McpServerTool(Name = "github_repository_unregister", Destructive = true, UseStructuredContent = true)]
    [Description("登録済みRepositoryをGithubieの設定とAllowlistから登録解除します。GitHub/ローカルRepositoryは削除しません。")]
    public async Task<GithubieToolResult<RepositoryMutationInfo>> UnregisterRepositoryAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        CancellationToken cancellationToken = default)
    {
        var result = await managementService.UnregisterAsync(repository, cancellationToken);
        return GithubieToolResultMapper.Map("repository_unregister", repository, result);
    }

    [McpServerTool(Name = "github_repository_moyai_project_set", Destructive = true, UseStructuredContent = true)]
    [Description("登録済みRepositoryへMoyai Project UUIDを対話承認後に対応付けます。サービス再起動なしでMoyai経由の要求に反映します。")]
    public async Task<GithubieToolResult<RepositoryMutationInfo>> SetMoyaiProjectAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Moyai Project UUID（Moyaiのlist_projectsのid）")] Guid moyai_project_id,
        CancellationToken cancellationToken = default)
    {
        var result = await managementService.SetMoyaiProjectAsync(repository, moyai_project_id, cancellationToken);
        return GithubieToolResultMapper.Map("repository_moyai_project_set", repository, result);
    }

    [McpServerTool(Name = "github_repository_update", Destructive = true, UseStructuredContent = true)]
    [Description("登録済みRepositoryのBranch PolicyとCommit作成者を対話承認後に更新します。GitHub識別情報とLocal Rootは変更しません。")]
    public async Task<GithubieToolResult<RepositoryMutationInfo>> UpdateRepositoryAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("直接Pushを許可するBranch")] IReadOnlyList<string> direct_push_branches,
        [Description("Pullを許可するBranch")] IReadOnlyList<string> pull_branches,
        [Description("直接Pushから保護するBranch")] IReadOnlyList<string> protected_branches,
        [Description("Release Tag対象Branch")] string tag_target_branch,
        [Description("許可するTag名の正規表現")] string tag_pattern,
        [Description("Push時にcleanな作業Treeを要求するか")] bool require_clean_working_tree = true,
        [Description("起動を許可するworkflow別Policy。省略時は既存設定を維持")] IReadOnlyDictionary<string, Application.Configuration.WorkflowPolicyOptions>? workflows = null,
        [Description("Commit作成者名。メールアドレスと同時指定、省略時は既存設定を維持")] string? commit_author_name = null,
        [Description("Commit作成者メールアドレス。名前と同時指定、省略時は既存設定を維持")] string? commit_author_email = null,
        CancellationToken cancellationToken = default)
    {
        var request = new RepositoryUpdateRequest(
            direct_push_branches, pull_branches, protected_branches,
            tag_target_branch, tag_pattern, require_clean_working_tree, workflows,
            commit_author_name, commit_author_email);
        var result = await managementService.UpdateAsync(repository, request, cancellationToken);
        return GithubieToolResultMapper.Map("repository_update", repository, result);
    }

    [McpServerTool(Name = "github_repository_settings_get", ReadOnly = true, UseStructuredContent = true)]
    [Description("登録済みRepositoryの許可済み設定を読み取ります。PR公開専用のsource許可リストを含みます。Git、GitHub、ファイルにはアクセスせず、秘密値や識別情報は返しません。作者nullは登録作者が未設定です。")]
    public GithubieToolResult<RepositorySettingsReadInfo> GetRepositorySettings(string repository)
    {
        if (managementService.TryGetSettings(repository, out var settings))
            return GithubieToolResult<RepositorySettingsReadInfo>.Success("repository_settings_get", repository, new(settings));
        return GithubieToolResult<RepositorySettingsReadInfo>.Failure("repository_settings_get", repository,
            new("repository_not_registered", "Repository is invalid or not registered."));
    }

    [McpServerTool(Name = "github_repository_settings_update", Destructive = true, UseStructuredContent = true)]
    [Description("登録済みRepositoryの指定設定だけを人の承認後に更新します。省略は保持、nullは拒否、空配列は明示指定、falseは明示値です。作者名とメールは必ず組で指定します。")]
    public async Task<GithubieToolResult<RepositoryMutationInfo>> UpdateRepositorySettingsAsync(
        string repository,
        [Description("変更する設定項目だけを指定します。未知項目とnullは拒否し、空配列とfalseは明示値として扱います。作者名とメールは組で指定します.")] RepositorySettingsInput changes,
        CancellationToken cancellationToken = default)
    {
        var parsed = changes?.ToChanges();
        if (parsed is null)
            return SettingsError(repository, "repository_settings_invalid", "Changes must contain supported non-null values; author name and email must be supplied together.");
        var result = await managementService.UpdateSettingsAsync(repository, parsed, cancellationToken);
        if (result.Error == RepositoryMutationError.InvalidPolicy || result.Error == RepositoryMutationError.InvalidAuthorIdentity)
            return SettingsError(repository, "repository_settings_invalid", "The requested settings are invalid.");
        if (result.Error == RepositoryMutationError.ApprovalDenied)
            return SettingsError(repository, "repository_settings_approval_cancelled", "Repository settings approval was denied or cancelled.");
        if (result.Error == RepositoryMutationError.PersistenceFailed)
            return SettingsError(repository, "repository_settings_write_failed", "Repository settings could not be saved.");
        return GithubieToolResultMapper.Map("repository_settings_update", repository, result);
    }

    private static GithubieToolResult<RepositoryMutationInfo> SettingsError(string repository, string code, string message) =>
        GithubieToolResult<RepositoryMutationInfo>.Failure("repository_settings_update", repository, new(code, message));

    [McpServerTool(Name = "github_repository_relocate", Destructive = true, UseStructuredContent = true)]
    [Description("登録済みRepositoryのLocal Rootだけを対話承認後に変更します。新しい場所は実在するGit Repositoryでjunction等を含まず、remoteが登録済みGitHub Repositoryと一致する必要があります。Token・Policy・作者設定・Moyai対応付けは保持し、サービス再起動なしで反映します。")]
    public async Task<GithubieToolResult<RepositoryRelocateInfo>> RelocateRepositoryAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("新しいLocal Rootの絶対パス（junction・symlinkを含まない実パス）")] string local_root,
        CancellationToken cancellationToken = default)
    {
        var result = await registrationService.RelocateAsync(repository, local_root, cancellationToken);
        return GithubieToolResultMapper.Map("repository_relocate", repository, result);
    }

    [McpServerTool(Name = "github_repository_rename", Destructive = true, UseStructuredContent = true)]
    [Description("Repository設定と暗号化Tokenを旧IDから新IDへ一括移行します。")]
    public async Task<GithubieToolResult<RepositoryMutationInfo>> RenameRepositoryAsync(
        [Description("現在のRepository ID")] string old_repository,
        [Description("新しいRepository ID")] string new_repository,
        CancellationToken cancellationToken = default)
    {
        var result = await managementService.RenameAsync(old_repository, new_repository, cancellationToken);
        return GithubieToolResultMapper.Map("repository_rename", old_repository, result);
    }

    [McpServerTool(Name = "github_repository_status", ReadOnly = true, UseStructuredContent = true)]
    [Description("指定リポジトリのGit状態(local/remote head, ahead/behind, working tree clean)を取得します。")]
    public async Task<GithubieToolResult<GitRepositoryStatus>> GetRepositoryStatusAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("使用するGitリモート名（Moyaiの`gitRemoteName`）。省略時は登録名、なければ登録RepositoryとURLが一致するリモートを自動解決")] string? remote = null,
        CancellationToken cancellationToken = default)
    {
        using var remoteScope = GitRemoteSelection.Begin(remote);
        var result = await gitGateway.GetStatusAsync(repository, cancellationToken);
        return GithubieToolResultMapper.Map("repository_status", repository, result);
    }

    [McpServerTool(Name = "github_repository_diff", ReadOnly = true, UseStructuredContent = true)]
    [Description("登録Repositoryのworking tree差分を取得します。")]
    public async Task<GithubieToolResult<GitRepositoryDiff>> GetRepositoryDiffAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("使用するGitリモート名（Moyaiの`gitRemoteName`）。省略時は登録名、なければ登録RepositoryとURLが一致するリモートを自動解決")] string? remote = null,
        CancellationToken cancellationToken = default)
    {
        using var remoteScope = GitRemoteSelection.Begin(remote);
        var result = await gitGateway.GetDiffAsync(repository, cancellationToken);
        return GithubieToolResultMapper.Map("repository_diff", repository, result);
    }

    [McpServerTool(Name = "github_repository_commit", Destructive = true, UseStructuredContent = true)]
    [Description("現在branchに全変更のlocal commitを作成し、branchとcommit_shaを返します。branch許可/保護設定には依存せず、detached HEAD・branch/HEAD競合を拒否します。pushは行いません。")]
    public async Task<GithubieToolResult<GitRepositoryCommit>> CommitRepositoryAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Commit message")] string message,
        [Description("使用するGitリモート名（Moyaiの`gitRemoteName`）。省略時は登録名、なければ登録RepositoryとURLが一致するリモートを自動解決")] string? remote = null,
        CancellationToken cancellationToken = default)
    {
        using var remoteScope = GitRemoteSelection.Begin(remote);
        var result = await gitGateway.CommitAsync(repository, message, cancellationToken);
        return GithubieToolResultMapper.Map("repository_commit", repository, result);
    }

    [McpServerTool(Name = "github_repository_commit_selected", Destructive = true, UseStructuredContent = true)]
    [Description("現在branchの指定HEAD上でpatchだけをlocal commitし、branchとcommit_shaを返します。branch許可/保護設定には依存せず、staged変更・detached HEAD・branch/HEAD競合を拒否します。")]
    public async Task<GithubieToolResult<GitRepositoryCommit>> CommitSelectedRepositoryAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Commit message")] string message,
        [Description("差分作成時点のHEAD。unborn branchでは空文字列。")] string expected_head,
        [Description("Commit対象のunified diff patch")] string patch,
        [Description("使用するGitリモート名（Moyaiの`gitRemoteName`）。")] string? remote = null,
        CancellationToken cancellationToken = default)
    {
        using var remoteScope = GitRemoteSelection.Begin(remote);
        var result = await gitGateway.CommitSelectedAsync(repository, message, expected_head, patch, cancellationToken);
        return GithubieToolResultMapper.Map("repository_commit_selected", repository, result);
    }

    [McpServerTool(Name = "github_repository_merge", Destructive = true, UseStructuredContent = true)]
    [Description("現在checkout中のローカルbranchへ、明示した取り込み元（ローカルbranch・remote追跡branch・tag・40桁SHA）をmergeします。作業ツリーがclean、branch名とHEAD、取り込み元SHAが指定と一致する場合だけ実行し、pushは行いません。衝突時の既定は中止で、作業ツリーとHEADを変更せずに衝突ファイル一覧（error.candidates）を返します。resolutionsで全衝突fileの解消方法を明示した場合だけcommitします。protected_branchesへの取り込みは拒否します。")]
    public async Task<GithubieToolResult<GitRepositoryMergeInfo>> MergeRepositoryAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("取り込み先として期待する現在branch名")] string branch,
        [Description("取り込み先branchの期待HEAD（40桁SHA）")] string expected_head,
        [Description("取り込み元の種類: branch（ローカルbranch）、remote_branch（例: origin/main）、tag、commit（40桁SHA）")] string source_kind,
        [Description("取り込み元。source_kindに対応する名前または40桁SHA。暗黙補完しません")] string source,
        [Description("取り込み元の期待commit SHA（40桁）")] string expected_source_sha,
        [Description("fast-forwardの扱い: allow（可能ならfast-forward）、never（常にmerge commit）、only（fast-forwardのみ）")] string fast_forward,
        [Description("merge commitのメッセージ。省略時は取り込み元とbranchから生成")] string? message = null,
        [Description("衝突の明示的な解消。各要素はpath、choice（current/source/content）、choice=contentのときcontent（解消済み全文）。指定のない衝突が残る場合はcommitしません")] IReadOnlyList<GitMergeResolution>? resolutions = null,
        CancellationToken cancellationToken = default)
    {
        var result = await gitGateway.MergeAsync(repository, branch, expected_head, source_kind, source, expected_source_sha,
            fast_forward, message, resolutions, cancellationToken);
        return GithubieToolResultMapper.Map("repository_merge", repository, result);
    }

    [McpServerTool(Name = "github_repository_stash_push", Destructive = true, UseStructuredContent = true)]
    [Description("指定したRepository相対pathだけの変更を、untracked fileも含めてstashします。paths省略時は全変更が対象です。")]
    public async Task<GithubieToolResult<GitStashEntry>> PushStashAsync(
        string repository, string message, IReadOnlyList<string>? paths = null,
        CancellationToken cancellationToken = default)
    {
        var result = await gitGateway.PushStashAsync(repository, message, paths, cancellationToken);
        return GithubieToolResultMapper.Map("repository_stash_push", repository, result);
    }

    [McpServerTool(Name = "github_repository_stash_list", ReadOnly = true, UseStructuredContent = true)]
    [Description("登録Repositoryのstash一覧を返します。")]
    public async Task<GithubieToolResult<IReadOnlyList<GitStashEntry>>> ListStashesAsync(
        string repository, CancellationToken cancellationToken = default)
    {
        var result = await gitGateway.ListStashesAsync(repository, cancellationToken);
        return GithubieToolResultMapper.Map("repository_stash_list", repository, result);
    }

    [McpServerTool(Name = "github_repository_stash_apply", Destructive = true, UseStructuredContent = true)]
    [Description("IDが一致する登録Repositoryのstashをindexとともに適用します。")]
    public async Task<GithubieToolResult<GitStashEntry>> ApplyStashAsync(
        string repository, string stash_id, CancellationToken cancellationToken = default)
    {
        var result = await gitGateway.ApplyStashAsync(repository, stash_id, cancellationToken);
        return GithubieToolResultMapper.Map("repository_stash_apply", repository, result);
    }

    [McpServerTool(Name = "github_repository_stash_drop", Destructive = true, UseStructuredContent = true)]
    [Description("IDが一致する登録Repositoryのstashを削除します。")]
    public async Task<GithubieToolResult<GitStashEntry>> DropStashAsync(
        string repository, string stash_id, CancellationToken cancellationToken = default)
    {
        var result = await gitGateway.DropStashAsync(repository, stash_id, cancellationToken);
        return GithubieToolResultMapper.Map("repository_stash_drop", repository, result);
    }

    [McpServerTool(Name = "github_repository_description_get", ReadOnly = true, UseStructuredContent = true)]
    [Description("登録済みリポジトリのDescriptionを取得します。")]
    public async Task<GithubieToolResult<GitHubRepositoryInfo>> GetRepositoryDescriptionAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.GetRepositoryAsync(repository, cancellationToken);
        return GithubieToolResultMapper.Map("repository_description_get", repository, result);
    }

    [McpServerTool(Name = "github_repository_description_update", Destructive = true, UseStructuredContent = true)]
    [Description("登録済みリポジトリのDescriptionを更新します。空文字列で削除します。")]
    public async Task<GithubieToolResult<GitHubRepositoryInfo>> UpdateRepositoryDescriptionAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("新しいDescription。空文字列で削除")] string description,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.UpdateRepositoryDescriptionAsync(repository, description, cancellationToken);
        return GithubieToolResultMapper.Map("repository_description_update", repository, result);
    }

    [McpServerTool(Name = "github_repository_topics_get", ReadOnly = true, UseStructuredContent = true)]
    [Description("登録済みリポジトリのTopics（About欄の分類ラベル）を取得します。")]
    public async Task<GithubieToolResult<GitHubRepositoryTopics>> GetRepositoryTopicsAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.GetRepositoryTopicsAsync(repository, cancellationToken);
        return GithubieToolResultMapper.Map("repository_topics_get", repository, result);
    }

    [McpServerTool(Name = "github_repository_topics_update", Destructive = true, UseStructuredContent = true)]
    [Description("登録済みリポジトリのTopicsを指定した一覧で丸ごと置き換えます。空の配列で全削除します。各Topicは英小文字・数字・ハイフン（先頭は英小文字か数字）で50文字以下、最大20件です。")]
    public async Task<GithubieToolResult<GitHubRepositoryTopics>> UpdateRepositoryTopicsAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("置き換え後のTopics一覧。空の配列で全削除")] string[] topics,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.ReplaceRepositoryTopicsAsync(repository, topics, cancellationToken);
        return GithubieToolResultMapper.Map("repository_topics_update", repository, result);
    }

    [McpServerTool(Name = "github_workflow_dispatch", Destructive = true, UseStructuredContent = true)]
    [Description("許可済みGitHub Actions workflowを許可ref・検証済みinputsで起動し、対応runを一意に特定します。")]
    public async Task<GithubieToolResult<GitHubWorkflowDispatchInfo>> DispatchWorkflowAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("設定で許可されたworkflowファイル名またはID")] string workflow,
        [Description("設定で許可されたGit ref")] string @ref,
        [Description("workflowごとの許可スキーマに適合するinputs")] IReadOnlyDictionary<string, string> inputs,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.DispatchWorkflowAsync(
            repository, new GitHubWorkflowDispatchRequest(workflow, @ref, inputs), cancellationToken);
        return GithubieToolResultMapper.Map("workflow_dispatch", repository, result);
    }

    [McpServerTool(Name = "github_workflow_run_get", ReadOnly = true, UseStructuredContent = true)]
    [Description("GitHub Actions workflow runをrun IDで取得します。log本文は返しません。")]
    public async Task<GithubieToolResult<GitHubWorkflowRunInfo>> GetWorkflowRunAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Workflow run ID")] long run_id,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.GetWorkflowRunAsync(repository, run_id, cancellationToken);
        return GithubieToolResultMapper.Map("workflow_run_get", repository, result);
    }

    [McpServerTool(Name = "github_workflow_run_list", ReadOnly = true, UseStructuredContent = true)]
    [Description("GitHub Actions workflow run一覧を最大100件取得します。log本文は返しません。")]
    public async Task<GithubieToolResult<IReadOnlyList<GitHubWorkflowRunInfo>>> ListWorkflowRunsAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("許可済みworkflow。省略時は全workflow")] string? workflow,
        [Description("許可branchフィルタ")] string? branch,
        [Description("Eventフィルタ")] string? event_name,
        [Description("Statusフィルタ")] string? status,
        [Description("取得上限。1から100")] int limit,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.ListWorkflowRunsAsync(
            repository, workflow, branch, event_name, status, limit, cancellationToken);
        return GithubieToolResultMapper.Map("workflow_run_list", repository, result);
    }

    [McpServerTool(Name = "github_fetch", UseStructuredContent = true)]
    [Description("設定済みRemoteからgit fetch相当を行います。")]
    public async Task<GithubieToolResult<Unit>> FetchAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("使用するGitリモート名（Moyaiの`gitRemoteName`）。省略時は登録名、なければ登録RepositoryとURLが一致するリモートを自動解決")] string? remote = null,
        CancellationToken cancellationToken = default)
    {
        using var remoteScope = GitRemoteSelection.Begin(remote);
        var result = await gitGateway.FetchAsync(repository, cancellationToken);
        return GithubieToolResultMapper.Map("fetch", repository, result);
    }

    [McpServerTool(Name = "github_pull", UseStructuredContent = true)]
    [Description("git pull --ff-only相当を行います。Fast-forward不能な場合はエラーを返します。")]
    public async Task<GithubieToolResult<Unit>> PullAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Pull対象branch")] string branch,
        [Description("使用するGitリモート名（Moyaiの`gitRemoteName`）。省略時は登録名、なければ登録RepositoryとURLが一致するリモートを自動解決")] string? remote = null,
        CancellationToken cancellationToken = default)
    {
        using var remoteScope = GitRemoteSelection.Begin(remote);
        var result = await gitGateway.PullAsync(repository, branch, cancellationToken);
        return GithubieToolResultMapper.Map("pull", repository, result);
    }

    [McpServerTool(Name = "github_branch_switch", Destructive = true, UseStructuredContent = true)]
    [Description("ローカルRepositoryを既存のローカルBranchへ切り替えます。未コミット変更がある場合は拒否し、RemoteからのfetchやBranch作成は行いません。")]
    public async Task<GithubieToolResult<GitBranchSwitchInfo>> SwitchBranchAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("切替先として既にローカルに存在するBranch名")] string branch,
        CancellationToken cancellationToken = default)
    {
        var result = await gitGateway.SwitchBranchAsync(repository, branch, cancellationToken);
        return GithubieToolResultMapper.Map("branch_switch", repository, result);
    }

    [McpServerTool(Name = "github_local_branch_create", Destructive = true, UseStructuredContent = true)]
    [Description("ローカルbranch、tag、または完全な40桁SHAを作成元にローカルbranchを作成します。作業Treeがdirtyまたはconflict中なら拒否し、remote通信やworktree切替は行いません。")]
    public async Task<GithubieToolResult<GitLocalBranchCreateInfo>> CreateLocalBranchAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("作成するローカルBranch名")] string branch,
        [Description("作成元のローカルBranch名、Tag名、または完全な40桁コミットSHA。必須")] string source,
        CancellationToken cancellationToken = default)
    {
        var result = await gitGateway.CreateLocalBranchAsync(repository, branch, source, cancellationToken);
        return GithubieToolResultMapper.Map("local_branch_create", repository, result);
    }

    [McpServerTool(Name = "github_push", Destructive = true, UseStructuredContent = true)]
    [Description("ローカルCommitをGitHubへPushします。mainなどProtected Branchへの直接Pushは拒否します。")]
    public async Task<GithubieToolResult<Unit>> PushAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("使用するGitリモート名（Moyaiの`gitRemoteName`）。省略時は登録名、なければ登録RepositoryとURLが一致するリモートを自動解決")] string? remote = null,
        CancellationToken cancellationToken = default)
    {
        using var remoteScope = GitRemoteSelection.Begin(remote);
        var result = await gitGateway.PushAsync(repository, cancellationToken);
        var mapped = GithubieToolResultMapper.Map("push", repository, result);
        if (mapped.Error?.Code is "repository_not_found" or "repository_not_allowed")
        {
            var candidates = repositoryAllowlist.RepositoryIds
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            return mapped with { Error = mapped.Error with { Candidates = candidates } };
        }

        return mapped;
    }

    [McpServerTool(Name = "github_history_rewrite", Destructive = true, UseStructuredContent = true)]
    [Description("複数のbranch/tag refをatomicかつforce-with-leaseで履歴訂正します。実更新は対話承認を要求します。")]
    public async Task<GithubieToolResult<GitHistoryRewriteResult>> RewriteHistoryAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("対象ref、新local SHA、期待remote SHAの一覧")] IReadOnlyList<GitHistoryRewriteRef> refs,
        [Description("更新せず検証計画だけを返すか")] bool dry_run,
        [Description("使用するGitリモート名（Moyaiの`gitRemoteName`）。省略時は登録名、なければ登録RepositoryとURLが一致するリモートを自動解決")] string? remote = null,
        CancellationToken cancellationToken = default)
    {
        using var remoteScope = GitRemoteSelection.Begin(remote);
        var result = await gitGateway.RewriteHistoryAsync(repository, refs, dry_run, cancellationToken);
        return GithubieToolResultMapper.Map("history_rewrite", repository, result);
    }

    [McpServerTool(Name = "github_branch_list", ReadOnly = true, UseStructuredContent = true)]
    [Description("Remote Branch一覧を取得します。")]
    public async Task<GithubieToolResult<IReadOnlyList<GitHubBranchInfo>>> ListBranchesAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.ListBranchesAsync(repository, cancellationToken);
        return GithubieToolResultMapper.Map("branch_list", repository, result);
    }

    [McpServerTool(Name = "github_provider_capabilities", ReadOnly = true, UseStructuredContent = true)]
    [Description("Repository Contractで利用できるGithubie操作を返します。未登録でも形式の正しいRepository IDなら、作成前の確認用にホスト全体の機能一覧を返し、repository_registered=falseで区別します。")]
    public Task<GithubieToolResult<GitHubProviderCapabilities>> GetProviderCapabilitiesAsync(
        string repository, CancellationToken cancellationToken)
    {
        // 機能一覧はRepositoryごとに変わらないため、未登録IDでも同じ内容を返します。
        // github_repository_createへ渡すIDは必ず未登録なので、作成前の能力確認に必要です。
        var registered = repositoryAllowlist.TryGet(repository, out _);
        if (!registered && !RepositoryId.TryNormalize(repository, out _))
            return Task.FromResult(GithubieToolResult<GitHubProviderCapabilities>.Failure(
                "provider_capabilities", repository, new("invalid_repository_id", "Repository ID is invalid.")));

        return Task.FromResult(GithubieToolResult<GitHubProviderCapabilities>.Success(
            "provider_capabilities", repository, new(true, true, true, true, true, true, true, true, true, true,
                true, true, true, true, true, true, true, true, true, true, true, true,
                branchProtectionGateway is not null, branchProtectionGateway is not null)
            {
                RepositoryMerge = true,
                RepositoryTopics = true,
                PullRequestPublishCreate = publicationService is not null,
                PullRequestPublishStatus = publicationService is not null,
                RepositoryRegistered = registered,
                Authentication = new(
                    GithubieIntegrationMode.IntegrationMode(options),
                    GithubieIntegrationMode.DirectConnection(options))
                {
                    OwnerAuthentication = options?.WindowsOwnerAuthentication == true
                        ? new(1, UserHostAuthenticationMode.WindowsOwner, "user_host_schema1", "windows_owner",
                            false, false, false, UserHostProtocol.CredentialHeader, UserHostProtocol.GenerationHeader,
                            GithubieAssertionPolicy.OperationNames) : null,
                },
            }));
    }

    [McpServerTool(Name = "github_branch_protection_get", ReadOnly = true, UseStructuredContent = true)]
    [Description("GitHub側のexact branch protectionを読み取ります。Githubie側のprotected_branchesやGitHub rulesetとは別です。")]
    public async Task<GithubieToolResult<GitHubBranchProtectionSnapshot>> GetBranchProtectionAsync(
        string repository, string branch, CancellationToken cancellationToken)
    {
        if (branchProtectionGateway is null)
            return GithubieToolResult<GitHubBranchProtectionSnapshot>.Failure("branch_protection_get", repository,
                new("branch_protection_unavailable", "Branch protection is unavailable."));
        var result = await branchProtectionGateway.GetAsync(repository, branch, cancellationToken);
        return GithubieToolResultMapper.Map("branch_protection_get", repository, result);
    }

    [McpServerTool(Name = "github_branch_protection_update", Destructive = true, UseStructuredContent = true)]
    [Description("GitHub側のexact branch protectionを対話承認後に設定・更新します。既存設定を保全できない場合は拒否します。")]
    public async Task<GithubieToolResult<GitHubBranchProtectionMutation>> UpdateBranchProtectionAsync(
        string repository, string branch,
        [Description("明示的な変更。nullの項目は保持します。")] GitHubBranchProtectionEdit edit,
        [Description("既存ruleを確認できず、branchも未保護と確認できた場合に新規作成を許可するか。")]
        bool create_if_missing, CancellationToken cancellationToken)
    {
        if (branchProtectionGateway is null)
            return GithubieToolResult<GitHubBranchProtectionMutation>.Failure("branch_protection_update", repository,
                new("branch_protection_unavailable", "Branch protection is unavailable."));
        var result = await branchProtectionGateway.UpdateAsync(repository, branch, edit, create_if_missing, cancellationToken);
        return GithubieToolResultMapper.Map("branch_protection_update", repository, result);
    }

    [McpServerTool(Name = "github_branch_protection_delete", Destructive = true, UseStructuredContent = true)]
    [Description("GitHub側のexact branch protectionを対話承認後に解除します。rulesetは解除しません。")]
    public async Task<GithubieToolResult<GitHubBranchProtectionMutation>> DeleteBranchProtectionAsync(
        string repository, string branch, CancellationToken cancellationToken)
    {
        if (branchProtectionGateway is null)
            return GithubieToolResult<GitHubBranchProtectionMutation>.Failure("branch_protection_delete", repository,
                new("branch_protection_unavailable", "Branch protection is unavailable."));
        var result = await branchProtectionGateway.DeleteAsync(repository, branch, cancellationToken);
        return GithubieToolResultMapper.Map("branch_protection_delete", repository, result);
    }

    [McpServerTool(Name = "github_branch_get", ReadOnly = true, UseStructuredContent = true)]
    [Description("指定Branchのhead commit sha等を取得します。")]
    public async Task<GithubieToolResult<GitHubBranchInfo>> GetBranchAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Branch名")] string branch,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.GetBranchAsync(repository, branch, cancellationToken);
        return GithubieToolResultMapper.Map("branch_get", repository, result);
    }

    [McpServerTool(Name = "github_branch_create", Destructive = true, UseStructuredContent = true)]
    [Description("許可されたBranchを明示した作成元から作成します。sourceは必須で、暗黙の補完は行いません。")]
    public async Task<GithubieToolResult<GitHubBranchInfo>> CreateBranchAsync(
        string repository, string branch,
        [Description("作成元のBranch名または完全な40桁コミットSHA。必須。省略・空白はエラー。")] string source,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.CreateBranchAsync(repository, branch, source, cancellationToken);
        return GithubieToolResultMapper.Map("branch_create", repository, result);
    }

    [McpServerTool(Name = "github_branch_delete", Destructive = true, UseStructuredContent = true)]
    [Description("許可された非保護Branchを削除します。")]
    public async Task<GithubieToolResult<bool>> DeleteBranchAsync(
        string repository, string branch, CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.DeleteBranchAsync(repository, branch, cancellationToken);
        return GithubieToolResultMapper.Map("branch_delete", repository, result);
    }

    [McpServerTool(Name = "github_pr_list", ReadOnly = true, UseStructuredContent = true)]
    [Description("Pull Request一覧を取得します。")]
    public async Task<GithubieToolResult<IReadOnlyList<GitHubPullRequestInfo>>> ListPullRequestsAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("状態フィルタ(open/closed/merged)")] GitHubPullRequestState? state,
        [Description("Sourceブランチフィルタ")] string? source,
        [Description("Destinationブランチフィルタ")] string? destination,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.ListPullRequestsAsync(repository, state, source, destination, cancellationToken);
        return GithubieToolResultMapper.Map("pr_list", repository, result);
    }

    [McpServerTool(Name = "github_pr_get", ReadOnly = true, UseStructuredContent = true)]
    [Description("Pull Requestの詳細を取得します。")]
    public async Task<GithubieToolResult<GitHubPullRequestInfo>> GetPullRequestAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Pull Request番号")] int pull_request_number,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.GetPullRequestAsync(repository, pull_request_number, cancellationToken);
        return GithubieToolResultMapper.Map("pr_get", repository, result);
    }

    [McpServerTool(Name = "github_issue_list", ReadOnly = true, UseStructuredContent = true)]
    [Description("GitHub Issue一覧を取得します。Pull Requestは含みません。")]
    public async Task<GithubieToolResult<IReadOnlyList<GitHubIssueInfo>>> ListIssuesAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("状態フィルタ(open/closed)。省略時は全状態")]
        GitHubIssueState? state,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.ListIssuesAsync(repository, state, cancellationToken);
        return GithubieToolResultMapper.Map("issue_list", repository, result);
    }

    [McpServerTool(Name = "github_issue_get", ReadOnly = true, UseStructuredContent = true)]
    [Description("GitHub Issueの詳細を取得します。Pull Request番号はIssueとして返しません。")]
    public async Task<GithubieToolResult<GitHubIssueInfo>> GetIssueAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Issue番号")] int issue_number,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.GetIssueAsync(repository, issue_number, cancellationToken);
        return GithubieToolResultMapper.Map("issue_get", repository, result);
    }

    [McpServerTool(Name = "github_pr_diff", ReadOnly = true, UseStructuredContent = true)]
    [Description("Pull Requestの差分(diff・変更統計)を取得します。")]
    public async Task<GithubieToolResult<GitHubPullRequestDiff>> GetPullRequestDiffAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Pull Request番号")] int pull_request_number,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.GetPullRequestDiffAsync(repository, pull_request_number, cancellationToken);
        return GithubieToolResultMapper.Map("pr_diff", repository, result);
    }

    [McpServerTool(Name = "github_pr_publish_create", Destructive = true, UseStructuredContent = true)]
    [Description("対話承認後に許可済みlocal sourceの固定SHAだけを新規公開しPRを作成します。既存remote refは更新しません。結果不明時はstatusで確認し、同operation_idの再送はmutationを再実行しません。")]
    public async Task<GithubieToolResult<Githubie.Application.Publishing.PrPublicationInfo>> PublishPullRequestAsync(
        string repository, string source_branch, string destination_branch, string expected_source_sha,
        string title, string operation_id, string? description = null, bool draft = false,
        CancellationToken cancellationToken = default)
    {
        if (publicationService is null) return PublicationUnavailable(repository, "pull_request_publish_create");
        var result = await publicationService.PublishAsync(repository,
            new(source_branch, destination_branch, expected_source_sha, title, description, draft, operation_id), cancellationToken);
        return PublicationResult(repository, "pull_request_publish_create", result);
    }

    [McpServerTool(Name = "github_pr_publish_status", ReadOnly = true, UseStructuredContent = true)]
    [Description("operation_idの永続結果とremote/PRを読み取り照合します。branch公開・PR作成は行いません。")]
    public async Task<GithubieToolResult<Githubie.Application.Publishing.PrPublicationInfo>> GetPublicationStatusAsync(
        string repository, string operation_id, CancellationToken cancellationToken = default)
    {
        if (publicationService is null) return PublicationUnavailable(repository, "pull_request_publish_status");
        return PublicationResult(repository, "pull_request_publish_status",
            await publicationService.GetStatusAsync(repository, operation_id, cancellationToken));
    }

    private static GithubieToolResult<Githubie.Application.Publishing.PrPublicationInfo> PublicationUnavailable(string repository, string operation) =>
        GithubieToolResult<Githubie.Application.Publishing.PrPublicationInfo>.Failure(operation, repository,
            new("provider_capability_missing", "Publication service is unavailable."));

    private static GithubieToolResult<Githubie.Application.Publishing.PrPublicationInfo> PublicationResult(
        string repository, string operation, Githubie.Application.Publishing.PrPublicationResult result) =>
        new(result.IsSuccess, operation, repository, result.Data,
            result.IsSuccess ? null : new GithubieToolError(result.ErrorCode!, "Publication operation did not complete.")
            {
                Outcome = result.Outcome,
                CorrelationId = Guid.TryParse(result.Data.OperationId, out var operationId) ? operationId.ToString("N") : Guid.NewGuid().ToString("N"),
                CommonCode = result.Outcome == "unknown" ? GithubieCommonErrorCode.ResultUnknown : GithubieCommonErrorCode.ProviderError,
                SuggestedAction = GithubieSuggestedAction.CheckStatus,
            });

    [McpServerTool(Name = "github_pr_create", Destructive = true, UseStructuredContent = true)]
    [Description("Repository設定で許可された経路のPull Requestを作成します。経路省略時は従来のdevelop→mainです。失敗・結果不明時に別経路で再送しないでください。")]
    public async Task<GithubieToolResult<GitHubPullRequestInfo>> CreatePullRequestAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("PRタイトル")] string title,
        [Description("PR説明")] string? description,
        [Description("Draft PRとして作成するか")] bool draft,
        [Description("Source branch。省略時はRepositoryのDevelopBranch")][Optional] string? source_branch,
        [Description("Destination branch。省略時はRepositoryのMainBranch")][Optional] string? destination_branch,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.CreatePullRequestAsync(repository, new GitHubPullRequestCreate(title, description, draft, source_branch, destination_branch), cancellationToken);
        return GithubieToolResultMapper.Map("pr_create", repository, result);
    }

    [McpServerTool(Name = "github_pr_merge", Destructive = true, UseStructuredContent = true)]
    [Description("Pull Requestをmergeします。State==open、Source/Destinationが許可経路であることを検証します。")]
    public async Task<GithubieToolResult<GitHubPullRequestInfo>> MergePullRequestAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Pull Request番号")] int pull_request_number,
        [Description("merge/squash/rebase。省略時はリポジトリ設定の既定値")] GitHubMergeMethod? merge_strategy,
        [Description("Merge commit message。nullは既定、空白のみは拒否します。")] string? message,
        CancellationToken cancellationToken,
        [Description("承認対象source commitの40桁SHA。owner/Moyai接続では必須です。")] string? expected_source_commit_sha = null)
    {
        var result = await gitHubGateway.MergePullRequestAsync(
            repository, new GitHubPullRequestMerge(pull_request_number, merge_strategy, message, expected_source_commit_sha)
            {
                RequireExpectedSourceCommit = options?.WindowsOwnerAuthentication == true || options?.ProviderAuthentication is not null,
            }, cancellationToken);
        return GithubieToolResultMapper.Map("pr_merge", repository, result);
    }

    [McpServerTool(Name = "github_pr_close", Destructive = true, UseStructuredContent = true)]
    [Description("未mergeのPull Requestを閉じます。GitHub上から削除はされません。")]
    public async Task<GithubieToolResult<GitHubPullRequestInfo>> ClosePullRequestAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Pull Request番号")] int pull_request_number,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.ClosePullRequestAsync(repository, pull_request_number, cancellationToken);
        return GithubieToolResultMapper.Map("pr_close", repository, result);
    }

    [McpServerTool(Name = "github_pr_reopen", Destructive = true, UseStructuredContent = true)]
    [Description("閉じた未mergeのPull Requestを再度開きます。")]
    public async Task<GithubieToolResult<GitHubPullRequestInfo>> ReopenPullRequestAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Pull Request番号")] int pull_request_number,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.ReopenPullRequestAsync(repository, pull_request_number, cancellationToken);
        return GithubieToolResultMapper.Map("pr_reopen", repository, result);
    }

    [McpServerTool(Name = "github_pr_comment_list", ReadOnly = true, UseStructuredContent = true)]
    [Description("Pull Request全体への会話Comment一覧を取得します。")]
    public async Task<GithubieToolResult<IReadOnlyList<GitHubPullRequestComment>>> ListPullRequestCommentsAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Pull Request番号")] int pull_request_number,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.ListPullRequestCommentsAsync(repository, pull_request_number, cancellationToken);
        return GithubieToolResultMapper.Map("pr_comment_list", repository, result);
    }

    [McpServerTool(Name = "github_pr_comment_create", Destructive = true, UseStructuredContent = true)]
    [Description("Pull Request全体へ会話Commentを追加します。")]
    public async Task<GithubieToolResult<GitHubPullRequestComment>> CreatePullRequestCommentAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Pull Request番号")] int pull_request_number,
        [Description("Comment本文")] string body,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.CreatePullRequestCommentAsync(repository, pull_request_number, body, cancellationToken);
        return GithubieToolResultMapper.Map("pr_comment_create", repository, result);
    }

    [McpServerTool(Name = "github_pr_review_approve", Destructive = true, UseStructuredContent = true)]
    [Description("開いているPull Requestを承認します。")]
    public async Task<GithubieToolResult<GitHubPullRequestReview>> ApprovePullRequestAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Pull Request番号")] int pull_request_number,
        [Description("任意のReview本文")] string? body,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.ApprovePullRequestAsync(repository, pull_request_number, body, cancellationToken);
        return GithubieToolResultMapper.Map("pr_review_approve", repository, result);
    }

    [McpServerTool(Name = "github_pr_review_request_changes", Destructive = true, UseStructuredContent = true)]
    [Description("開いているPull Requestへ変更を要求します。Review本文は必須です。")]
    public async Task<GithubieToolResult<GitHubPullRequestReview>> RequestPullRequestChangesAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Pull Request番号")] int pull_request_number,
        [Description("変更要求のReview本文")] string body,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.RequestPullRequestChangesAsync(repository, pull_request_number, body, cancellationToken);
        return GithubieToolResultMapper.Map("pr_review_request_changes", repository, result);
    }

    [McpServerTool(Name = "github_tag_push", Destructive = true, UseStructuredContent = true)]
    [Description("既存の許可されたLocal TagをRemoteへ明示的にPushします。")]
    public async Task<GithubieToolResult<Unit>> PushTagAsync(
        string repository, string tag,
        [Description("使用するGitリモート名（Moyaiの`gitRemoteName`）。省略時は登録名、なければ登録RepositoryとURLが一致するリモートを自動解決")] string? remote = null,
        CancellationToken cancellationToken = default)
    {
        using var remoteScope = GitRemoteSelection.Begin(remote);
        var result = await gitGateway.PushTagAsync(repository, tag, cancellationToken);
        return GithubieToolResultMapper.Map("tag_push", repository, result);
    }

    [McpServerTool(Name = "github_tag_list", ReadOnly = true, UseStructuredContent = true)]
    [Description("Repository Tag一覧を取得します。")]
    public async Task<GithubieToolResult<IReadOnlyList<GitHubTagInfo>>> ListTagsAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.ListTagsAsync(repository, cancellationToken);
        return GithubieToolResultMapper.Map("tag_list", repository, result);
    }

    [McpServerTool(Name = "github_tag_get", ReadOnly = true, UseStructuredContent = true)]
    [Description("Tag詳細を取得します。")]
    public async Task<GithubieToolResult<GitHubTagInfo>> GetTagAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Tag名")] string tag,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.GetTagAsync(repository, tag, cancellationToken);
        return GithubieToolResultMapper.Map("tag_get", repository, result);
    }

    [McpServerTool(Name = "github_tag_create", Destructive = true, UseStructuredContent = true)]
    [Description("明示したbranchまたは完全な40桁commit SHAを作成元としてRelease Tagを作成します。")]
    public async Task<GithubieToolResult<GitHubTagInfo>> CreateTagAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Tag名(例: v1.0.0)")] string tag,
        [Description("作成元branch名または完全な40桁commit SHA（必須）")] string source,
        [Description("Annotated tag message")] string? message,
        [Description("使用するGitリモート名（Moyaiの`gitRemoteName`）。省略時は登録名、なければ登録RepositoryとURLが一致するリモートを自動解決")] string? remote = null,
        CancellationToken cancellationToken = default)
    {
        using var remoteScope = GitRemoteSelection.Begin(remote);
        var result = await gitHubGateway.CreateTagAsync(repository, tag, source, message, cancellationToken);
        if (!result.IsSuccess) return GithubieToolResultMapper.Map("tag_create", repository, result);

        var persisted = await gitGateway.PersistTagAsync(repository, tag, cancellationToken);
        if (!persisted.IsSuccess)
        {
            var error = GithubieToolResultMapper.Map("tag_create", repository, persisted).Error!;
            return GithubieToolResult<GitHubTagInfo>.Failure("tag_create", repository, error);
        }

        return GithubieToolResultMapper.Map("tag_create", repository, result);
    }

    [McpServerTool(Name = "github_tag_delete", Destructive = true, UseStructuredContent = true)]
    [Description("Tagを削除します。")]
    public async Task<GithubieToolResult<bool>> DeleteTagAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Tag名")] string tag,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.DeleteTagAsync(repository, tag, cancellationToken);
        return GithubieToolResultMapper.Map("tag_delete", repository, result);
    }

    [McpServerTool(Name = "github_release_list", ReadOnly = true, UseStructuredContent = true)]
    [Description("Release一覧を取得します。")]
    public async Task<GithubieToolResult<IReadOnlyList<GitHubReleaseInfo>>> ListReleasesAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.ListReleasesAsync(repository, cancellationToken);
        return GithubieToolResultMapper.Map("release_list", repository, result);
    }

    [McpServerTool(Name = "github_release_get", ReadOnly = true, UseStructuredContent = true)]
    [Description("TagからRelease詳細を取得します。")]
    public async Task<GithubieToolResult<GitHubReleaseInfo>> GetReleaseAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Tag名（version指定時は省略可）")] string? tag = null,
        [Description("Release版（v接頭辞なし）")] string? version = null,
        [Description("Moyai互換のProject ID。repositoryと一致する場合のみ許可")] string? project = null,
        CancellationToken cancellationToken = default)
    {
        var input = ResolveLifecycleInput(repository, project, tag, version);
        if (input is null) return InvalidRelease(repository, "release_get");
        var result = await gitHubGateway.GetReleaseAsync(repository, input, cancellationToken);
        return GithubieToolResultMapper.Map("release_get", repository, result);
    }

    [McpServerTool(Name = "github_release_update", Destructive = true, UseStructuredContent = true)]
    [Description("Release名、本文、draft、prereleaseを更新し、tag_name指定時は既存Tagへ付け直します。")]
    public async Task<GithubieToolResult<GitHubReleaseInfo>> UpdateReleaseAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Release ID")] long release_id,
        [Description("Release名。変更しない場合はnull")] string? name,
        [Description("Release本文。変更しない場合はnull")] string? body,
        [Description("Draft。変更しない場合はnull")] bool? draft,
        [Description("Pre-release。変更しない場合はnull")] bool? prerelease,
        [Description("付け直し先の既存Tag名。Tag Policyに合う既存Tagだけ指定できます。変更しない場合はnull")] string? tag_name = null,
        CancellationToken cancellationToken = default)
    {
        var result = await gitHubGateway.UpdateReleaseAsync(
            repository, release_id, new GitHubReleaseUpdate(name, body, draft, prerelease, tag_name), cancellationToken);
        return GithubieToolResultMapper.Map("release_update", repository, result);
    }

    [McpServerTool(Name = "github_release_asset_upload", Destructive = true, UseStructuredContent = true)]
    [Description("既存Releaseへ成果物を追加し、明示指定時だけ同名成果物を置換します。")]
    public async Task<GithubieToolResult<GitHubReleaseInfo>> UploadReleaseAssetsAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("Release ID")] long release_id,
        [Description("Repository local root配下の成果物絶対パス一覧")] IReadOnlyList<string> assets,
        [Description("同名成果物を置換するか")] bool replace_existing,
        CancellationToken cancellationToken)
    {
        var result = await gitHubGateway.UploadReleaseAssetsAsync(
            repository, new GitHubReleaseAssetUpload(release_id, assets, replace_existing), cancellationToken);
        return GithubieToolResultMapper.Map("release_asset_upload", repository, result);
    }

    [McpServerTool(Name = "github_release_create", Destructive = true, Idempotent = true, UseStructuredContent = true)]
    [Description("既存TagからReleaseを作成します。Moyaiのversion指定ではdraftとして作成します。")]
    public async Task<GithubieToolResult<GitHubReleaseInfo>> CreateReleaseAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("既存Tag名（version指定時は省略可）")] string? tag = null,
        [Description("Release名")] string? name = null,
        [Description("Release note")] string? body = null,
        [Description("Draftのまま保持するか")] bool? draft = null,
        [Description("Pre-releaseとして扱うか")] bool prerelease = false,
        [Description("Repository local root配下の添付ファイル絶対パス一覧")] IReadOnlyList<string>? assets = null,
        [Description("Release版（v接頭辞なし）")] string? version = null,
        [Description("単一の成果物パス")] string? artifact_path = null,
        [Description("Release notes")] string? notes = null,
        [Description("Moyai互換のProject ID。repositoryと一致する場合のみ許可")] string? project = null,
        CancellationToken cancellationToken = default)
    {
        var resolvedTag = ResolveLifecycleInput(repository, project, tag, version);
        if (resolvedTag is null) return InvalidRelease(repository, "release_create");
        var resolvedAssets = assets?.ToList() ?? [];
        if (!string.IsNullOrWhiteSpace(artifact_path)) resolvedAssets.Add(artifact_path);
        var result = await gitHubGateway.CreateReleaseAsync(
            repository, new GitHubReleaseCreate(resolvedTag, name ?? version ?? resolvedTag, notes ?? body,
                draft ?? version is not null, prerelease, resolvedAssets), cancellationToken);
        return GithubieToolResultMapper.Map("release_create", repository, result);
    }

    [McpServerTool(Name = "github_release_publish", Destructive = true, Idempotent = true, UseStructuredContent = true)]
    [Description("versionに対応するdraft Releaseを公開し、任意の成果物を添付します。")]
    public async Task<GithubieToolResult<GitHubReleaseInfo>> PublishReleaseAsync(
        string repository, string version, string? artifact_path = null, string? notes = null,
        string? project = null, CancellationToken cancellationToken = default)
    {
        var tag = ResolveLifecycleInput(repository, project, null, version);
        if (tag is null) return InvalidRelease(repository, "release_publish");
        var current = await gitHubGateway.GetReleaseAsync(repository, tag, cancellationToken);
        if (!current.IsSuccess && current.Error == GitHubError.ReleaseNotFound)
        {
            var releases = await gitHubGateway.ListReleasesAsync(repository, cancellationToken);
            if (!releases.IsSuccess)
                return GithubieToolResultMapper.Map<GitHubReleaseInfo>("release_publish", repository,
                    GitHubResult<GitHubReleaseInfo>.FailureFrom(releases));
            var matchingReleases = releases.Value!.Where(release =>
                string.Equals(release.Tag, tag, StringComparison.Ordinal)).Take(2).ToArray();
            if (matchingReleases.Length > 1)
                current = GitHubResult<GitHubReleaseInfo>.Failure(GitHubError.ReleaseAlreadyExists);
            else if (matchingReleases.Length == 1)
                current = GitHubResult<GitHubReleaseInfo>.Success(matchingReleases[0]);
        }
        if (!current.IsSuccess) return GithubieToolResultMapper.Map("release_publish", repository, current);
        var release = current;
        if (!string.IsNullOrWhiteSpace(artifact_path))
            release = await gitHubGateway.UploadReleaseAssetsAsync(repository,
                new GitHubReleaseAssetUpload(current.Value!.Id, [artifact_path], true), cancellationToken);
        if (!release.IsSuccess) return GithubieToolResultMapper.Map("release_publish", repository, release);
        // 公開時もTagを明示し、draftのTagが「untagged-…」へ置き換わったまま公開されないようにする。
        var result = await gitHubGateway.UpdateReleaseAsync(repository, current.Value!.Id,
            new GitHubReleaseUpdate(null, notes, false, null, tag), cancellationToken);
        return GithubieToolResultMapper.Map("release_publish", repository, result);
    }

    [McpServerTool(Name = "github_release_draft_delete", Destructive = true, Idempotent = false, UseStructuredContent = true)]
    [Description("Release IDで指定したdraft Releaseだけを削除します。公開済みReleaseとTagは削除しません。")]
    public async Task<GithubieToolResult<bool>> DeleteDraftReleaseAsync(
        [Description("Githubie内部のRepository ID")] string repository,
        [Description("削除するdraft Release ID")] long release_id,
        CancellationToken cancellationToken = default)
    {
        var result = await gitHubGateway.DeleteDraftReleaseAsync(repository, release_id, cancellationToken);
        return GithubieToolResultMapper.Map("release_draft_delete", repository, result);
    }

    [McpServerTool(Name = "github_release_withdraw", Destructive = true, Idempotent = false, UseStructuredContent = true)]
    [Description("versionに対応するReleaseを削除します。Tagは保持します。")]
    public async Task<GithubieToolResult<bool>> WithdrawReleaseAsync(
        string repository, string version, string? project = null, CancellationToken cancellationToken = default)
    {
        var tag = ResolveLifecycleInput(repository, project, null, version);
        if (tag is null) return GithubieToolResult<bool>.Failure("release_withdraw", repository,
            new GithubieToolError("invalid_release", "The release input is invalid."));
        var current = await gitHubGateway.GetReleaseAsync(repository, tag, cancellationToken);
        if (!current.IsSuccess)
            return GithubieToolResultMapper.Map<bool>("release_withdraw", repository,
                GitHubResult<bool>.FailureFrom(current));
        var result = await gitHubGateway.DeleteReleaseAsync(repository, current.Value!.Id, cancellationToken);
        return GithubieToolResultMapper.Map("release_withdraw", repository, result);
    }

    private static string? ResolveLifecycleInput(string repository, string? project, string? tag, string? version)
    {
        if (!string.IsNullOrWhiteSpace(project) && !string.Equals(project, repository, StringComparison.Ordinal)) return null;
        if (!string.IsNullOrWhiteSpace(tag) && !string.IsNullOrWhiteSpace(version))
            return string.Equals(tag, $"v{version}", StringComparison.Ordinal) ? tag : null;
        if (!string.IsNullOrWhiteSpace(tag)) return tag;
        if (string.IsNullOrWhiteSpace(version) || version.StartsWith('v') || version.Length > 128 ||
            version.Any(char.IsWhiteSpace) || version.Any(char.IsControl)) return null;
        return $"v{version}";
    }

    private static GithubieToolResult<GitHubReleaseInfo> InvalidRelease(string repository, string operation) =>
        GithubieToolResult<GitHubReleaseInfo>.Failure(operation, repository,
            new GithubieToolError("invalid_release", "The release input is invalid."));

    [McpServerTool(Name = "get_version", ReadOnly = true, UseStructuredContent = true)]
    [Description("Githubie Serverのバージョンを取得します。")]
    public GithubieToolResult<string> GetVersion()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";
        return GithubieToolResult<string>.Success("get_version", string.Empty, version);
    }
}
