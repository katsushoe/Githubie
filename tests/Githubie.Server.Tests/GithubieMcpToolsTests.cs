using System.Reflection;
using System.Text.Json;
using Githubie.Application.Git;
using Githubie.Application.GitHub;
using Githubie.Application.Repositories;
using FluentAssertions;
using ModelContextProtocol.Server;
using NSubstitute;
using Xunit;

namespace Githubie.Server.Tests;

/// <summary>
/// 公開Tool一覧を型リフレクションで固定検証する契約テストです。
/// Tool追加・変更時は本テストの期待値も更新してください。
/// `McpServerToolAttribute.Destructive`はMCP仕様のdestructiveHint既定値(true)をそのまま返すため、
/// 明示指定の有無をリフレクションで判定できません。destructiveHintの実配線は実機のtools/list応答で確認済みです。
/// </summary>
public sealed class GithubieMcpToolsTests
{
    [Fact]
    public void BranchCreate_SchemaRequiresSource()
    {
        var gateway = Substitute.For<IGitHubRepositoryGateway>();
        var instance = CreateTools(gateway);
        var tool = McpServerTool.Create(typeof(GithubieMcpTools).GetMethod(nameof(GithubieMcpTools.CreateBranchAsync))!, instance);

        tool.ProtocolTool.InputSchema.GetProperty("required").EnumerateArray()
            .Select(item => item.GetString()).Should().Contain("source");
    }

    [Fact]
    public void LocalBranchCreate_CapabilityMatchesToolSchemaAndAssertionScope()
    {
        var instance = CreateTools(Substitute.For<IGitHubRepositoryGateway>());
        var method = typeof(GithubieMcpTools).GetMethod(nameof(GithubieMcpTools.CreateLocalBranchAsync))!;
        var tool = McpServerTool.Create(method, instance);

        tool.ProtocolTool.Name.Should().Be("github_local_branch_create");
        tool.ProtocolTool.InputSchema.GetProperty("required").EnumerateArray()
            .Select(item => item.GetString()).Should().Contain(["repository", "branch", "source"]);
        GithubieAssertionPolicy.TryGetScopes(tool.ProtocolTool.Name, out string[] scopes).Should().BeTrue();
        scopes.Should().Equal("repository.branch.write");
    }

    [Fact]
    public void PullRequestCreateSchemaExposesOptionalRouteFields()
    {
        var instance = CreateTools(Substitute.For<IGitHubRepositoryGateway>());
        var tool = McpServerTool.Create(typeof(GithubieMcpTools).GetMethod(nameof(GithubieMcpTools.CreatePullRequestAsync))!, instance);
        var schema = tool.ProtocolTool.InputSchema;

        schema.GetProperty("properties").TryGetProperty("source_branch", out _).Should().BeTrue();
        schema.GetProperty("properties").TryGetProperty("destination_branch", out _).Should().BeTrue();
        schema.GetProperty("required").EnumerateArray().Select(item => item.GetString())
            .Should().NotContain(["source_branch", "destination_branch"]);
    }

    [Fact]
    public void PullRequestCreateSchemaAndAssertionScopeMatchProviderContract()
    {
        var instance = CreateTools(Substitute.For<IGitHubRepositoryGateway>());
        var method = typeof(GithubieMcpTools).GetMethod(nameof(GithubieMcpTools.CreatePullRequestAsync))!;
        var tool = McpServerTool.Create(method, instance);

        tool.ProtocolTool.Name.Should().Be("github_pr_create");
        tool.ProtocolTool.InputSchema.GetProperty("required").EnumerateArray()
            .Select(item => item.GetString()).Should().Contain(["repository", "title", "description", "draft"]);
        tool.ProtocolTool.InputSchema.GetProperty("properties").EnumerateObject().Select(property => property.Name)
            .Should().Contain(["source_branch", "destination_branch"]);
        GithubieAssertionPolicy.TryGetScopes(tool.ProtocolTool.Name, out string[] scopes).Should().BeTrue();
        scopes.Should().Equal("provider.githubie.pull_request.write");
    }

    [Fact]
    public void RepositorySettingsUpdateSchemaRequiresRepositoryAndChanges()
    {
        var instance = CreateTools(Substitute.For<IGitHubRepositoryGateway>());
        var tool = McpServerTool.Create(typeof(GithubieMcpTools).GetMethod(nameof(GithubieMcpTools.UpdateRepositorySettingsAsync))!, instance);
        tool.ProtocolTool.InputSchema.GetProperty("required").EnumerateArray()
            .Select(item => item.GetString()).Should().Contain(["repository", "changes"]);
        var changesSchema = tool.ProtocolTool.InputSchema.GetProperty("properties").GetProperty("changes");
        changesSchema.GetProperty("type").GetString().Should().Be("object");
        changesSchema.GetProperty("properties").EnumerateObject().Select(p => p.Name)
            .Should().Contain(["commit_author_name", "commit_author_email", "require_clean_working_tree", "direct_push_branches", "pr_publication_source_branches"]);
    }

    [Theory]
    [InlineData("{\"pr_publication_source_branches\":[]}", true)]
    [InlineData("{\"pr_publication_source_branches\":[\"docs/topic\"]}", true)]
    [InlineData("{\"pr_publication_source_branches\":null}", false)]
    public void RepositorySettingsInput_PublicationList_PreservesPresenceAndRejectsNull(string json, bool valid)
    {
        var input = JsonSerializer.Deserialize<RepositorySettingsInput>(json)!;
        input.HasPrPublicationSourceBranches.Should().BeTrue();
        var changes = input.ToChanges();
        (changes is not null).Should().Be(valid);
        if (valid)
        {
            changes!.HasPrPublicationSourceBranches.Should().BeTrue();
            changes.PrPublicationSourceBranches.Should().Equal(input.PrPublicationSourceBranches!);
        }
    }

    [Fact]
    public async Task RepositorySettingsUpdate_RejectsNullAndEmptyChangesBeforeCallingService()
    {
        var management = Substitute.For<IRepositoryManagementService>();
        var tools = new GithubieMcpTools(Substitute.For<IGitGateway>(), Substitute.For<IGitHubRepositoryGateway>(),
            Substitute.For<IRepositoryRegistrationService>(), management, new RepositoryAllowlist(new Dictionary<string, Githubie.Application.Configuration.RepositoryOptions>()));
        var nullChanges = JsonSerializer.Deserialize<RepositorySettingsInput>("{\"commit_author_name\":null,\"commit_author_email\":\"writer@example.com\"}")!;
        var emptyChanges = new RepositorySettingsInput();

        (await tools.UpdateRepositorySettingsAsync("sample", nullChanges, TestContext.Current.CancellationToken)).Error!.Code.Should().Be("repository_settings_invalid");
        (await tools.UpdateRepositorySettingsAsync("sample", emptyChanges, TestContext.Current.CancellationToken)).Error!.Code.Should().Be("repository_settings_invalid");
        await management.DidNotReceive().UpdateSettingsAsync(Arg.Any<string>(), Arg.Any<RepositorySettingsChanges>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void RepositorySettingsGet_ReturnsAllowlistedRegisteredValuesWithoutGitHubAccess()
    {
        var expected = new RepositorySettings(["develop"], ["main"], ["develop", "main"], "^v[0-9]+$", "main", true, null, null, [new("develop", "main")]);
        var management = Substitute.For<IRepositoryManagementService>();
        management.TryGetSettings("sample", out Arg.Any<RepositorySettings>())
            .Returns(callInfo => { callInfo[1] = expected; return true; });
        var gitHub = Substitute.For<IGitHubRepositoryGateway>();
        var git = Substitute.For<IGitGateway>();
        var tools = new GithubieMcpTools(git, gitHub, Substitute.For<IRepositoryRegistrationService>(), management,
            new RepositoryAllowlist(new Dictionary<string, Githubie.Application.Configuration.RepositoryOptions>()));

        var result = tools.GetRepositorySettings("sample");

        result.Ok.Should().BeTrue();
        result.Data!.Settings.Should().BeEquivalentTo(expected);
        result.Data.Settings.CommitAuthorName.Should().BeNull();
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        json.RootElement.GetProperty("data").GetProperty("settings").GetProperty("direct_push_branches")
            .EnumerateArray().Select(value => value.GetString()).Should().Equal("develop");
        json.RootElement.GetProperty("data").GetProperty("settings").GetProperty("commit_author_name").ValueKind
            .Should().Be(JsonValueKind.Null);
        _ = gitHub.DidNotReceive().GetRepositoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        _ = git.DidNotReceive().GetStatusAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RepositorySettingsUpdate_ReturnsApprovalAndActualChangedFields()
    {
        var settings = new RepositorySettings(["develop"], ["main"], ["develop"], "^v[0-9]+$", "main", true,
            "Registered Writer", "writer@example.com", [new("develop", "main")]);
        var management = Substitute.For<IRepositoryManagementService>();
        management.UpdateSettingsAsync("sample", Arg.Any<RepositorySettingsChanges>(), Arg.Any<CancellationToken>())
            .Returns(RepositoryMutationResult.Success(new RepositoryMutationInfo(true, "sample")
            {
                Settings = settings,
                ChangedFields = ["commit_author_name", "commit_author_email"],
            }));
        var tools = new GithubieMcpTools(Substitute.For<IGitGateway>(), Substitute.For<IGitHubRepositoryGateway>(),
            Substitute.For<IRepositoryRegistrationService>(), management,
            new RepositoryAllowlist(new Dictionary<string, Githubie.Application.Configuration.RepositoryOptions>()));
        var changes = new RepositorySettingsInput { CommitAuthorName = "Registered Writer", CommitAuthorEmail = "writer@example.com" };

        var result = await tools.UpdateRepositorySettingsAsync("sample", changes, TestContext.Current.CancellationToken);

        result.Ok.Should().BeTrue();
        result.Data!.Approved.Should().BeTrue();
        result.Data.ChangedFields.Should().Equal("commit_author_name", "commit_author_email");
        result.Data.Settings.Should().BeEquivalentTo(settings);
    }

    [Theory]
    [InlineData("github_repository_stash_list", "repository.read")]
    [InlineData("github_repository_stash_push", "repository.stash.write")]
    [InlineData("github_repository_stash_apply", "repository.stash.write")]
    [InlineData("github_repository_stash_drop", "repository.stash.write")]
    [InlineData("github_repository_settings_get", "repository.read")]
    public void StashToolsUseLeastPrivilegeAssertionScopes(string tool, string expectedScope)
    {
        GithubieAssertionPolicy.TryGetScopes(tool, out string[] scopes).Should().BeTrue();
        scopes.Should().Equal(expectedScope);
    }

    [Fact]
    public void BranchSwitchToolUsesRepositoryBranchWriteScope()
    {
        GithubieAssertionPolicy.TryGetScopes("github_branch_switch", out string[] scopes).Should().BeTrue();
        scopes.Should().Equal("repository.branch.write");
    }

    [Fact]
    public void LocalBranchCreateToolUsesRepositoryBranchWriteScope()
    {
        GithubieAssertionPolicy.TryGetScopes("github_local_branch_create", out string[] scopes).Should().BeTrue();
        scopes.Should().Equal("repository.branch.write");
    }

    [Fact]
    public void SelectedCommitToolUsesRepositoryCommitScope()
    {
        GithubieAssertionPolicy.TryGetScopes("github_repository_commit_selected", out string[] scopes).Should().BeTrue();
        scopes.Should().Equal("repository.commit");
    }

    [Fact]
    public void RepositorySettingsUpdateUsesDedicatedSettingsScope()
    {
        GithubieAssertionPolicy.TryGetScopes("github_repository_settings_update", out string[] scopes).Should().BeTrue();
        scopes.Should().Equal("repository.settings.write");
    }

    [Theory]
    [InlineData("release/base")]
    [InlineData("1111111111111111111111111111111111111111")]
    public async Task BranchCreate_ForwardsSourceThroughAudit(string source)
    {
        var gateway = Substitute.For<IGitHubRepositoryGateway>();
        var audit = Substitute.For<IGithubieAuditLogger>();
        gateway.CreateBranchAsync("sample", "develop", source, Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubBranchInfo>.Success(new("develop", "sha", false)));
        var tools = CreateTools(new AuditedGitHubRepositoryGateway(gateway, audit));

        var result = await tools.CreateBranchAsync("sample", "develop", source, TestContext.Current.CancellationToken);

        result.Ok.Should().BeTrue();
        await gateway.Received(1).CreateBranchAsync("sample", "develop", source, Arg.Any<CancellationToken>());
        audit.Received(1).Write(Arg.Is<GithubieAuditEvent>(e => e.Tool == "github_branch_create" && e.Result == "success" && e.Source == source));
    }

    [Fact]
    public async Task PrMerge_Rejection_AuditAndResponseShareCorrelationIdAndGitHubReason()
    {
        const string reason = "GitHub HTTP 405: Merge commits are not allowed on this repository.";
        var gateway = Substitute.For<IGitHubRepositoryGateway>();
        var audit = Substitute.For<IGithubieAuditLogger>();
        gateway.MergePullRequestAsync("sample", Arg.Any<GitHubPullRequestMerge>(), Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubPullRequestInfo>.Failure(GitHubError.PullRequestMergeRejected, reason, 405));
        var tools = CreateTools(new AuditedGitHubRepositoryGateway(gateway, audit));

        var result = await tools.MergePullRequestAsync("sample", 37, null, null, TestContext.Current.CancellationToken);

        result.Ok.Should().BeFalse();
        result.Error!.Code.Should().Be("pull_request_merge_rejected");
        result.Error.Diagnostic.Should().Be(reason);
        audit.Received(1).Write(Arg.Is<GithubieAuditEvent>(e =>
            e.Tool == "github_pr_merge"
            && e.Result == "failure"
            && e.Diagnostic == reason
            && e.CorrelationId == result.Error.CorrelationId));
    }

    [Fact]
    public async Task TagCreate_PersistsTheTagInTheSameRegisteredRepositoryBeforeSuccess()
    {
        const string repository = "sample";
        const string tag = "v1.2.3";
        const string sha = "1111111111111111111111111111111111111111";
        var gitGateway = Substitute.For<IGitGateway>();
        var gitHubGateway = Substitute.For<IGitHubRepositoryGateway>();
        gitHubGateway.CreateTagAsync(repository, tag, sha, null, Arg.Any<CancellationToken>()).Returns(GitHubResult<GitHubTagInfo>.Success(new(tag, sha, null, null, null)));
        gitGateway.PersistTagAsync(repository, tag, Arg.Any<CancellationToken>()).Returns(GitGatewayResult<Unit>.Success(Unit.Value));
        var tools = new GithubieMcpTools(gitGateway, gitHubGateway, Substitute.For<IRepositoryRegistrationService>(), Substitute.For<IRepositoryManagementService>(), new RepositoryAllowlist(new Dictionary<string, Githubie.Application.Configuration.RepositoryOptions>()));
        var result = await tools.CreateTagAsync(repository, tag, sha, null, cancellationToken: TestContext.Current.CancellationToken);
        result.Ok.Should().BeTrue();
        await gitGateway.Received(1).PersistTagAsync(repository, tag, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProviderCapabilities_DeclaresRemoteResolution()
    {
        var gitHubGateway = Substitute.For<IGitHubRepositoryGateway>();
        gitHubGateway.GetRepositoryAsync("sample", Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubRepositoryInfo>.Failure(GitHubError.AuthenticationFailed));
        var allowlist = new RepositoryAllowlist(new Dictionary<string, Githubie.Application.Configuration.RepositoryOptions>
        {
            ["sample"] = new("owner", "repo", "C:\\repo", "origin", "develop", "main", ["develop"], ["develop"], ["main"], "main", "^v", "merge", true),
        });
        var tools = new GithubieMcpTools(Substitute.For<IGitGateway>(), gitHubGateway, Substitute.For<IRepositoryRegistrationService>(), Substitute.For<IRepositoryManagementService>(), allowlist);

        var result = await tools.GetProviderCapabilitiesAsync("sample", TestContext.Current.CancellationToken);

        result.Ok.Should().BeTrue();
        result.Data!.RemoteResolution.Should().Be(new GitHubRemoteResolution(1, "repository_url"));
        result.Data.BranchSwitch.Should().BeTrue();
        result.Data.LocalBranchCreate.Should().BeTrue();
        result.Data.PrCreate.Should().BeTrue();
        result.Data.RepositoryCommitSelected.Should().BeTrue();
        result.Data.RepositoryMerge.Should().BeTrue();
        result.Data.RepositoryTopics.Should().BeTrue();
        GithubieAssertionPolicy.OperationNames.Should().Contain("github_repository_merge")
            .And.Contain("github_repository_topics_get").And.Contain("github_repository_topics_update");
        System.Text.Json.JsonSerializer.Serialize(result.Data, new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower })
            .Should().Contain("\"remote_resolution\":{\"version\":1,\"mode\":\"repository_url\"}")
            .And.Contain("\"branch_switch\":true")
            .And.Contain("\"local_branch_create\":true")
            .And.Contain("\"pr_create\":true")
            .And.Contain("\"repository_topics\":true");
        await gitHubGateway.DidNotReceive().GetRepositoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProviderCapabilities_UnregisteredValidRepositoryReturnsHostCapabilitiesWithoutGitHubRequest()
    {
        var gitHubGateway = Substitute.For<IGitHubRepositoryGateway>();
        var options = new Githubie.Application.Configuration.GithubieOptions(45460, "/mcp",
            new Dictionary<string, Githubie.Application.Configuration.RepositoryOptions>()) { WindowsOwnerSid = "S-1-5-21-test" };
        var tools = new GithubieMcpTools(Substitute.For<IGitGateway>(), gitHubGateway, Substitute.For<IRepositoryRegistrationService>(),
            Substitute.For<IRepositoryManagementService>(),
            new RepositoryAllowlist(new Dictionary<string, Githubie.Application.Configuration.RepositoryOptions>()), options);

        var result = await tools.GetProviderCapabilitiesAsync("newrepo", TestContext.Current.CancellationToken);

        result.Ok.Should().BeTrue();
        result.Data!.RepositoryRegistered.Should().BeFalse();
        result.Data.RepositoryCreate.Should().BeTrue();
        result.Data.Authentication!.OwnerAuthentication!.Operations.Should().Contain("github_repository_create");
        System.Text.Json.JsonSerializer.Serialize(result.Data, new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower })
            .Should().Contain("\"repository_registered\":false")
            .And.Contain("\"repository_create\":true");
        await gitHubGateway.DidNotReceive().GetRepositoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProviderCapabilities_UnregisteredAndRegisteredIdsReturnTheSameCapabilities()
    {
        var allowlist = new RepositoryAllowlist(new Dictionary<string, Githubie.Application.Configuration.RepositoryOptions>
        {
            ["sample"] = new("owner", "repo", "C:\\repo", "origin", "develop", "main", ["develop"], ["develop"], ["main"], "main", "^v", "merge", true),
        });
        var tools = new GithubieMcpTools(Substitute.For<IGitGateway>(), Substitute.For<IGitHubRepositoryGateway>(),
            Substitute.For<IRepositoryRegistrationService>(), Substitute.For<IRepositoryManagementService>(), allowlist);

        var registered = await tools.GetProviderCapabilitiesAsync("sample", TestContext.Current.CancellationToken);
        var unregistered = await tools.GetProviderCapabilitiesAsync("Unknown", TestContext.Current.CancellationToken);

        registered.Data!.RepositoryRegistered.Should().BeTrue();
        unregistered.Data!.RepositoryRegistered.Should().BeFalse();
        (unregistered.Data with { RepositoryRegistered = true }).Should().BeEquivalentTo(registered.Data);
    }

    [Theory]
    [InlineData("moyai-unregistered-probe")]
    [InlineData("1repo")]
    [InlineData("")]
    public async Task ProviderCapabilities_InvalidUnregisteredRepositoryIdFailsWithTypedError(string repository)
    {
        var tools = new GithubieMcpTools(Substitute.For<IGitGateway>(), Substitute.For<IGitHubRepositoryGateway>(),
            Substitute.For<IRepositoryRegistrationService>(), Substitute.For<IRepositoryManagementService>(),
            new RepositoryAllowlist(new Dictionary<string, Githubie.Application.Configuration.RepositoryOptions>()));

        var result = await tools.GetProviderCapabilitiesAsync(repository, TestContext.Current.CancellationToken);

        result.Ok.Should().BeFalse();
        result.Error!.Code.Should().Be("invalid_repository_id");
    }

    [Fact]
    public async Task Status_RemoteArgument_IsVisibleToTheGatewayOnlyDuringTheCall()
    {
        var gitGateway = Substitute.For<IGitGateway>();
        string? observed = null;
        gitGateway.GetStatusAsync("sample", Arg.Any<CancellationToken>()).Returns(_ =>
        {
            observed = GitRemoteSelection.Current;
            return GitGatewayResult<GitRepositoryStatus>.Failure(GitGatewayError.RemoteNotFound);
        });
        var tools = new GithubieMcpTools(gitGateway, Substitute.For<IGitHubRepositoryGateway>(), Substitute.For<IRepositoryRegistrationService>(), Substitute.For<IRepositoryManagementService>(), new RepositoryAllowlist(new Dictionary<string, Githubie.Application.Configuration.RepositoryOptions>()));

        var result = await tools.GetRepositoryStatusAsync("sample", "github-origin-https", TestContext.Current.CancellationToken);

        observed.Should().Be("github-origin-https");
        GitRemoteSelection.Current.Should().BeNull();
        result.Error!.Code.Should().Be("provider_remote_not_found");
    }

    [Fact]
    public async Task TagCreate_WhenLocalPersistenceFails_ReturnsTypedFailure()
    {
        const string repository = "sample";
        const string tag = "v1.2.3";
        const string sha = "1111111111111111111111111111111111111111";
        var gitGateway = Substitute.For<IGitGateway>();
        var gitHubGateway = Substitute.For<IGitHubRepositoryGateway>();
        gitHubGateway.CreateTagAsync(repository, tag, sha, null, Arg.Any<CancellationToken>()).Returns(GitHubResult<GitHubTagInfo>.Success(new(tag, sha, null, null, null)));
        gitGateway.PersistTagAsync(repository, tag, Arg.Any<CancellationToken>()).Returns(GitGatewayResult<Unit>.Failure(GitGatewayError.GitFailed, "tag collision"));
        var tools = new GithubieMcpTools(gitGateway, gitHubGateway, Substitute.For<IRepositoryRegistrationService>(), Substitute.For<IRepositoryManagementService>(), new RepositoryAllowlist(new Dictionary<string, Githubie.Application.Configuration.RepositoryOptions>()));
        var result = await tools.CreateTagAsync(repository, tag, sha, null, cancellationToken: TestContext.Current.CancellationToken);
        result.Ok.Should().BeFalse();
        result.Error!.Code.Should().Be("git_failed");
        result.Error.Diagnostic.Should().Be("tag collision");
    }

    [Fact]
    public async Task ReleaseCreate_MoyaiVersionContract_CreatesDraftForVTag()
    {
        var gateway = Substitute.For<IGitHubRepositoryGateway>();
        gateway.CreateReleaseAsync("sample", Arg.Any<GitHubReleaseCreate>(), Arg.Any<CancellationToken>())
            .Returns(call => GitHubResult<GitHubReleaseInfo>.Success(new(
                1, call.ArgAt<GitHubReleaseCreate>(1).Tag, "1.2.3", true, false, "https://example.com", [])));
        var tools = CreateTools(gateway);

        var result = await tools.CreateReleaseAsync(
            "sample", version: "1.2.3", notes: "notes", project: "sample",
            cancellationToken: TestContext.Current.CancellationToken);

        result.Ok.Should().BeTrue();
        await gateway.Received(1).CreateReleaseAsync("sample",
            Arg.Is<GitHubReleaseCreate>(request => request.Tag == "v1.2.3" && request.Draft && request.Body == "notes"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReleasePublish_AfterDraftCreateWithArtifact_FindsDraftAndIsIdempotent()
    {
        var gateway = Substitute.For<IGitHubRepositoryGateway>();
        var asset = new GitHubReleaseAssetInfo("artifact.zip", 231, "https://example.com/artifact.zip", 20);
        var release = new GitHubReleaseInfo(10, "v1.2.3", "1.2.3", true, false, "https://example.com", [asset]);
        gateway.CreateReleaseAsync("sample", Arg.Any<GitHubReleaseCreate>(), Arg.Any<CancellationToken>())
            .Returns(_ => GitHubResult<GitHubReleaseInfo>.Success(release));
        gateway.GetReleaseAsync("sample", "v1.2.3", Arg.Any<CancellationToken>())
            .Returns(_ => release.Draft
                ? GitHubResult<GitHubReleaseInfo>.Failure(GitHubError.ReleaseNotFound)
                : GitHubResult<GitHubReleaseInfo>.Success(release));
        gateway.ListReleasesAsync("sample", Arg.Any<CancellationToken>())
            .Returns(_ => GitHubResult<IReadOnlyList<GitHubReleaseInfo>>.Success([release]));
        gateway.UpdateReleaseAsync("sample", 10, Arg.Any<GitHubReleaseUpdate>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                release = release with { Draft = call.ArgAt<GitHubReleaseUpdate>(2).Draft ?? release.Draft };
                return GitHubResult<GitHubReleaseInfo>.Success(release);
            });
        var tools = CreateTools(gateway);

        var created = await tools.CreateReleaseAsync(
            "sample", version: "1.2.3", artifact_path: "artifact.zip", project: "sample",
            cancellationToken: TestContext.Current.CancellationToken);
        var published = await tools.PublishReleaseAsync(
            "sample", "1.2.3", project: "sample", cancellationToken: TestContext.Current.CancellationToken);
        var repeated = await tools.PublishReleaseAsync(
            "sample", "1.2.3", project: "sample", cancellationToken: TestContext.Current.CancellationToken);

        created.Ok.Should().BeTrue();
        published.Ok.Should().BeTrue();
        repeated.Ok.Should().BeTrue();
        release.Draft.Should().BeFalse();
        release.Assets.Should().ContainSingle().Which.Should().Be(asset);
        await gateway.Received(2).UpdateReleaseAsync("sample", 10,
            Arg.Is<GitHubReleaseUpdate>(request => request.Draft == false), Arg.Any<CancellationToken>());
        await gateway.DidNotReceive().UploadReleaseAssetsAsync(
            Arg.Any<string>(), Arg.Any<GitHubReleaseAssetUpload>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReleaseWithdraw_DeletesReleaseButNotTag()
    {
        var gateway = Substitute.For<IGitHubRepositoryGateway>();
        gateway.GetReleaseAsync("sample", "v1.2.3", Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubReleaseInfo>.Success(new(7, "v1.2.3", "1.2.3", false, false, "https://example.com", [])));
        gateway.DeleteReleaseAsync("sample", 7, Arg.Any<CancellationToken>()).Returns(GitHubResult<bool>.Success(true));
        var tools = CreateTools(gateway);

        var result = await tools.WithdrawReleaseAsync(
            "sample", "1.2.3", "sample", TestContext.Current.CancellationToken);

        result.Ok.Should().BeTrue();
        await gateway.Received(1).DeleteReleaseAsync("sample", 7, Arg.Any<CancellationToken>());
        await gateway.DidNotReceive().DeleteTagAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReleaseDraftDelete_DeletesDraftById()
    {
        var gateway = Substitute.For<IGitHubRepositoryGateway>();
        gateway.DeleteDraftReleaseAsync("sample", 42, Arg.Any<CancellationToken>())
            .Returns(GitHubResult<bool>.Success(true));
        var tools = CreateTools(gateway);

        var result = await tools.DeleteDraftReleaseAsync(
            "sample", 42, TestContext.Current.CancellationToken);

        result.Ok.Should().BeTrue();
        await gateway.Received(1).DeleteDraftReleaseAsync("sample", 42, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(GitHubError.BranchSourceInvalid, "branch_source_invalid")]
    [InlineData(GitHubError.BranchSourceNotFound, "branch_source_not_found")]
    [InlineData(GitHubError.TagSourceInvalid, "tag_source_invalid")]
    [InlineData(GitHubError.TagSourceNotFound, "tag_source_not_found")]
    public void BranchCreate_MapsSourceErrors(GitHubError error, string code) =>
        GithubieToolResultMapper.MapError(error).Code.Should().Be(code);

    private static GithubieMcpTools CreateTools(IGitHubRepositoryGateway gateway) => new(
        Substitute.For<IGitGateway>(), gateway, Substitute.For<IRepositoryRegistrationService>(),
        Substitute.For<IRepositoryManagementService>(), new RepositoryAllowlist(new Dictionary<string, Githubie.Application.Configuration.RepositoryOptions>()));

    private static readonly string[] ExpectedToolNames =
    [
        "github_pr_publish_create",
        "github_pr_publish_status",
        "list_projects",
        "github_repository_status",
        "github_repository_diff",
        "github_repository_commit",
        "github_repository_commit_selected",
        "github_repository_merge",
        "github_repository_stash_push",
        "github_repository_stash_list",
        "github_repository_stash_apply",
        "github_repository_stash_drop",
        "github_repository_description_get",
        "github_repository_description_update",
        "github_repository_topics_get",
        "github_repository_topics_update",
        "github_workflow_dispatch",
        "github_workflow_run_get",
        "github_workflow_run_list",
        "github_repository_register",
        "github_repository_create",
        "github_repository_unregister",
        "github_repository_moyai_project_set",
            "github_repository_update",
        "github_repository_settings_get",
        "github_repository_settings_update",
            "github_repository_rename",
            "github_repository_relocate",
        "github_fetch",
        "github_pull",
        "github_branch_switch",
        "github_local_branch_create",
        "github_push",
        "github_history_rewrite",
        "github_branch_list",
        "github_branch_get",
        "github_branch_protection_get",
        "github_branch_protection_update",
        "github_branch_protection_delete",
        "github_provider_capabilities",
        "github_branch_create",
        "github_branch_delete",
        "github_pr_list",
        "github_pr_get",
        "github_issue_list",
        "github_issue_get",
        "github_pr_diff",
        "github_pr_create",
        "github_pr_merge",
        "github_pr_close",
        "github_pr_reopen",
        "github_pr_comment_list",
        "github_pr_comment_create",
        "github_pr_review_approve",
        "github_pr_review_request_changes",
        "github_tag_list",
        "github_tag_get",
        "github_tag_create",
        "github_tag_delete",
        "github_tag_push",
        "github_release_list",
        "github_release_get",
        "github_release_update",
        "github_release_asset_upload",
        "github_release_create",
        "github_release_publish",
        "github_release_draft_delete",
        "github_release_withdraw",
        "get_version",
    ];

    private static readonly string[] ExpectedReadOnlyTools =
    [
        "github_pr_publish_status",
        "list_projects",
        "github_repository_status",
        "github_repository_settings_get",
        "github_repository_diff",
        "github_repository_stash_list",
        "github_repository_description_get",
        "github_repository_topics_get",
        "github_workflow_run_get",
        "github_workflow_run_list",
        "github_branch_list",
        "github_branch_get",
        "github_branch_protection_get",
        "github_provider_capabilities",
        "github_pr_list",
        "github_pr_get",
        "github_issue_list",
        "github_issue_get",
        "github_pr_diff",
        "github_pr_comment_list",
        "github_tag_list",
        "github_tag_get",
        "github_release_list",
        "github_release_get",
        "get_version",
    ];

    private static IReadOnlyList<(MethodInfo Method, McpServerToolAttribute Attribute)> GetToolMethods() =>
        typeof(GithubieMcpTools)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Select(m => (Method: m, Attribute: m.GetCustomAttribute<McpServerToolAttribute>()))
            .Where(x => x.Attribute is not null)
            .Select(x => (x.Method, x.Attribute!))
            .ToArray();

    [Fact]
    public void ToolNames_MatchExpectedSet()
    {
        var names = GetToolMethods().Select(t => t.Attribute.Name).ToArray();

        names.Should().BeEquivalentTo(ExpectedToolNames);
    }

    [Fact]
    public void ReadOnlyTools_MatchExpectedSet()
    {
        var readOnly = GetToolMethods().Where(t => t.Attribute.ReadOnly).Select(t => t.Attribute.Name).ToArray();

        readOnly.Should().BeEquivalentTo(ExpectedReadOnlyTools);
    }

    [Fact]
    public void AllToolNames_HaveGithubPrefixOrAreDocumentedExceptions()
    {
        foreach (var (_, attribute) in GetToolMethods())
        {
            (attribute.Name!.StartsWith("github_", StringComparison.Ordinal)
                || attribute.Name is "get_version" or "list_projects")
                .Should().BeTrue($"tool '{attribute.Name}' should use the github_ prefix");
        }
    }

    [Fact]
    public void AllParameterNames_AreSnakeCase()
    {
        // 実機検証で発見した回帰防止: MCP Tool入力スキーマはメソッドのC#パラメータ名をそのまま使うため、
        // camelCase(例: pullRequestNumber)のまま公開するとstructured outputのsnake_caseと不整合になる。
        foreach (var (method, _) in GetToolMethods())
        {
            foreach (var parameter in method.GetParameters())
            {
                if (parameter.ParameterType == typeof(CancellationToken))
                {
                    continue;
                }

                parameter.Name.Should().NotMatchRegex("[A-Z]", $"parameter '{parameter.Name}' on '{method.Name}' should be snake_case");
            }
        }
    }
}
