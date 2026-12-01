using FluentAssertions;
using Githubie.Application.Configuration;
using Githubie.Application.GitHub;
using Githubie.Application.Repositories;
using NSubstitute;
using Xunit;

namespace Githubie.Application.Tests;

public sealed class GitHubReleaseGatewayTests
{
    private const string Repository = "sample";
    private const string Sha = "1111111111111111111111111111111111111111";
    private readonly IGitHubApiClient _api = Substitute.For<IGitHubApiClient>();
    private readonly GitHubRepositoryGateway _gateway;

    public GitHubReleaseGatewayTests()
    {
        var options = new RepositoryOptions(
            "owner", "repo", "C:\\repo", "origin", "develop", "main", ["develop"], ["develop", "main"], ["main"],
            "main", "^v[0-9]+\\.[0-9]+\\.[0-9]+\\.[0-9]+$", "merge", true);
        _gateway = new GitHubRepositoryGateway(new RepositoryAllowlist(new Dictionary<string, RepositoryOptions> { [Repository] = options }), _api);
    }

    [Fact]
    public async Task CreateReleaseAsync_TagTargetsCurrentMain_DelegatesToApi()
    {
        var request = new GitHubReleaseCreate("v1.2.0.0", "Release", null, false, false, ["C:\\repo\\a.zip"]);
        _api.GetTagAsync(Repository, "owner", "repo", request.Tag, Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubTagInfo>.Success(new(request.Tag, Sha, null, null, null)));
        _api.GetBranchAsync(Repository, "owner", "repo", "main", Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubBranchInfo>.Success(new("main", Sha, true)));
        _api.CreateReleaseAsync(Repository, "owner", "repo", "C:\\repo", request, Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubReleaseInfo>.Success(new(1, request.Tag, request.Name, false, false, "https://example.com", [])));

        var result = await _gateway.CreateReleaseAsync(Repository, request, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        await _api.Received(1).CreateReleaseAsync(Repository, "owner", "repo", "C:\\repo", request, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateReleaseAsync_TagDoesNotTargetCurrentMain_RejectsBeforeCreate()
    {
        var request = new GitHubReleaseCreate("v1.2.0.0", "Release", null, false, false, ["C:\\repo\\a.zip"]);
        _api.GetTagAsync(Repository, "owner", "repo", request.Tag, Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubTagInfo>.Success(new(request.Tag, Sha, null, null, null)));
        _api.GetBranchAsync(Repository, "owner", "repo", "main", Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubBranchInfo>.Success(new("main", new string('2', 40), true)));

        var result = await _gateway.CreateReleaseAsync(Repository, request, TestContext.Current.CancellationToken);

        result.Error.Should().Be(GitHubError.TagTargetNotAllowed);
        await _api.DidNotReceive().CreateReleaseAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<GitHubReleaseCreate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateReleaseAsync_RetagToExistingAllowedTag_DelegatesToApi()
    {
        var request = new GitHubReleaseUpdate(null, null, null, null, "v1.2.0.0");
        _api.GetTagAsync(Repository, "owner", "repo", "v1.2.0.0", Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubTagInfo>.Success(new("v1.2.0.0", Sha, null, null, null)));
        _api.UpdateReleaseAsync(Repository, "owner", "repo", 42, request, Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubReleaseInfo>.Success(new(42, "v1.2.0.0", "Release", false, false, "https://example.com", [])));

        var result = await _gateway.UpdateReleaseAsync(Repository, 42, request, TestContext.Current.CancellationToken);

        result.Value!.Tag.Should().Be("v1.2.0.0");
    }

    [Fact]
    public async Task UpdateReleaseAsync_RetagToMissingTag_RejectsBeforeUpdate()
    {
        _api.GetTagAsync(Repository, "owner", "repo", "v1.2.0.0", Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubTagInfo>.Failure(GitHubError.TagNotFound));

        var result = await _gateway.UpdateReleaseAsync(Repository, 42,
            new GitHubReleaseUpdate(null, null, null, null, "v1.2.0.0"), TestContext.Current.CancellationToken);

        result.Error.Should().Be(GitHubError.TagNotFound);
        await _api.DidNotReceive().UpdateReleaseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<long>(), Arg.Any<GitHubReleaseUpdate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateReleaseAsync_RetagOutsideTagPolicy_RejectsWithoutApiCalls()
    {
        var result = await _gateway.UpdateReleaseAsync(Repository, 42,
            new GitHubReleaseUpdate(null, null, null, null, "untagged-5d88043e7213ab939f7b"), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeFalse();
        await _api.DidNotReceive().GetTagAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _api.DidNotReceive().UpdateReleaseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<long>(), Arg.Any<GitHubReleaseUpdate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteDraftReleaseAsync_DraftWithMatchingId_DeletesRelease()
    {
        _api.ListReleasesAsync(Repository, "owner", "repo", Arg.Any<CancellationToken>())
            .Returns(GitHubResult<IReadOnlyList<GitHubReleaseInfo>>.Success(
                [new(42, "v1.2.0.0", "Release", true, false, "https://example.com", [])]));
        _api.DeleteReleaseAsync(Repository, "owner", "repo", 42, Arg.Any<CancellationToken>())
            .Returns(GitHubResult<bool>.Success(true));

        var result = await _gateway.DeleteDraftReleaseAsync(
            Repository, 42, TestContext.Current.CancellationToken);

        result.Value.Should().BeTrue();
        await _api.Received(1).DeleteReleaseAsync(
            Repository, "owner", "repo", 42, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteDraftReleaseAsync_PublishedRelease_RejectsBeforeDelete()
    {
        _api.ListReleasesAsync(Repository, "owner", "repo", Arg.Any<CancellationToken>())
            .Returns(GitHubResult<IReadOnlyList<GitHubReleaseInfo>>.Success(
                [new(42, "v1.2.0.0", "Release", false, false, "https://example.com", [])]));

        var result = await _gateway.DeleteDraftReleaseAsync(
            Repository, 42, TestContext.Current.CancellationToken);

        result.Error.Should().Be(GitHubError.ReleaseNotDraft);
        await _api.DidNotReceive().DeleteReleaseAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<long>(), Arg.Any<CancellationToken>());
    }

    private const string PlaceholderTag = "untagged-5d88043e7213ab939f7b";

    [Fact]
    public async Task DeleteTagAsync_GitHubPlaceholderTagUsedOnlyByDraft_DeletesTag()
    {
        _api.ListReleasesAsync(Repository, "owner", "repo", Arg.Any<CancellationToken>())
            .Returns(GitHubResult<IReadOnlyList<GitHubReleaseInfo>>.Success(
                [new(42, PlaceholderTag, "Release", true, false, "https://example.com", [])]));
        _api.DeleteTagAsync(Repository, "owner", "repo", PlaceholderTag, Arg.Any<CancellationToken>())
            .Returns(GitHubResult<bool>.Success(true));

        var result = await _gateway.DeleteTagAsync(Repository, PlaceholderTag, TestContext.Current.CancellationToken);

        result.Value.Should().BeTrue();
        await _api.Received(1).DeleteTagAsync(Repository, "owner", "repo", PlaceholderTag, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteTagAsync_GitHubPlaceholderTagUsedByPublishedRelease_RejectsBeforeDelete()
    {
        _api.ListReleasesAsync(Repository, "owner", "repo", Arg.Any<CancellationToken>())
            .Returns(GitHubResult<IReadOnlyList<GitHubReleaseInfo>>.Success(
                [new(42, PlaceholderTag, "Release", false, false, "https://example.com", [])]));

        var result = await _gateway.DeleteTagAsync(Repository, PlaceholderTag, TestContext.Current.CancellationToken);

        result.Error.Should().Be(GitHubError.TagInUseByRelease);
        await _api.DidNotReceive().DeleteTagAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteTagAsync_ReleaseListFails_RejectsBeforeDelete()
    {
        _api.ListReleasesAsync(Repository, "owner", "repo", Arg.Any<CancellationToken>())
            .Returns(GitHubResult<IReadOnlyList<GitHubReleaseInfo>>.Failure(GitHubError.NetworkError));

        var result = await _gateway.DeleteTagAsync(Repository, PlaceholderTag, TestContext.Current.CancellationToken);

        result.Error.Should().Be(GitHubError.NetworkError);
        await _api.DidNotReceive().DeleteTagAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("release-1")]
    [InlineData("untagged-5D88043E7213AB939F7B")]
    [InlineData("untagged-5d88043e7213ab939f7")]
    public async Task DeleteTagAsync_TagOutsidePolicyAndPlaceholderForm_RejectsWithoutApiCalls(string tag)
    {
        var result = await _gateway.DeleteTagAsync(Repository, tag, TestContext.Current.CancellationToken);

        result.Error.Should().Be(GitHubError.TagInvalid);
        await _api.DidNotReceive().ListReleasesAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _api.DidNotReceive().DeleteTagAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteTagAsync_PolicyTag_DeletesWithoutReleaseCheck()
    {
        _api.DeleteTagAsync(Repository, "owner", "repo", "v1.2.0.0", Arg.Any<CancellationToken>())
            .Returns(GitHubResult<bool>.Success(true));

        var result = await _gateway.DeleteTagAsync(Repository, "v1.2.0.0", TestContext.Current.CancellationToken);

        result.Value.Should().BeTrue();
        await _api.DidNotReceive().ListReleasesAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
