using FluentAssertions;
using Githubie.Application.Configuration;
using Githubie.Application.GitHub;
using Githubie.Application.Repositories;
using NSubstitute;
using Xunit;

namespace Githubie.Application.Tests;

public sealed class GitHubRepositoryTopicsGatewayTests
{
    private readonly IGitHubApiClient _api = Substitute.For<IGitHubApiClient>();
    private readonly GitHubRepositoryGateway _gateway;

    public GitHubRepositoryTopicsGatewayTests()
    {
        var options = new RepositoryOptions(
            "owner", "repo", "C:\\repo", "origin", "develop", "main", ["develop"], ["develop", "main"], ["main"],
            "main", "^v[0-9]+\\.[0-9]+\\.[0-9]+$", "merge", true);
        _gateway = new GitHubRepositoryGateway(
            new RepositoryAllowlist(new Dictionary<string, RepositoryOptions> { ["sample"] = options }), _api);
    }

    [Theory]
    [InlineData("csharp,mcp-server,2fa")]
    [InlineData("")]
    public async Task Replace_ValidTopics_AreSentUnchanged(string list)
    {
        var topics = list.Split(',', StringSplitOptions.RemoveEmptyEntries);
        _api.ReplaceRepositoryTopicsAsync("sample", "owner", "repo", Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(GitHubResult<GitHubRepositoryTopics>.Success(new("owner", "repo", topics)));

        var result = await _gateway.ReplaceRepositoryTopicsAsync("sample", topics, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Topics.Should().Equal(topics);
        await _api.Received(1).ReplaceRepositoryTopicsAsync("sample", "owner", "repo",
            Arg.Is<IReadOnlyList<string>>(sent => sent.SequenceEqual(topics)), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("CSharp")]
    [InlineData("-leading")]
    [InlineData("has space")]
    [InlineData("under_score")]
    [InlineData("")]
    [InlineData("日本語")]
    public async Task Replace_InvalidTopic_IsRejectedWithoutCallingGitHub(string topic)
    {
        var result = await _gateway.ReplaceRepositoryTopicsAsync("sample", ["valid", topic], TestContext.Current.CancellationToken);

        result.Error.Should().Be(GitHubError.RepositoryTopicsInvalid);
        result.Diagnostic.Should().Contain("index 1");
        await _api.DidNotReceive().ReplaceRepositoryTopicsAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Replace_LengthCountAndDuplicateLimits_AreEnforced()
    {
        _api.ReplaceRepositoryTopicsAsync("sample", "owner", "repo", Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(call => GitHubResult<GitHubRepositoryTopics>.Success(new("owner", "repo", call.ArgAt<IReadOnlyList<string>>(3))));
        (await _gateway.ReplaceRepositoryTopicsAsync("sample", [new string('a', 50)], TestContext.Current.CancellationToken)).Error
            .Should().NotBe(GitHubError.RepositoryTopicsInvalid);
        (await _gateway.ReplaceRepositoryTopicsAsync("sample", [new string('a', 51)], TestContext.Current.CancellationToken)).Error
            .Should().Be(GitHubError.RepositoryTopicsInvalid);
        var twentyOne = Enumerable.Range(1, 21).Select(i => $"t{i}").ToArray();
        (await _gateway.ReplaceRepositoryTopicsAsync("sample", twentyOne, TestContext.Current.CancellationToken)).Error
            .Should().Be(GitHubError.RepositoryTopicsInvalid);
        (await _gateway.ReplaceRepositoryTopicsAsync("sample", ["dup", "dup"], TestContext.Current.CancellationToken)).Diagnostic
            .Should().Contain("duplicate");
    }

    [Fact]
    public async Task Topics_UnknownRepository_IsRejected()
    {
        var result = await _gateway.GetRepositoryTopicsAsync("unknown", TestContext.Current.CancellationToken);
        result.Error.Should().Be(GitHubError.RepositoryNotFound);
        await _api.DidNotReceive().GetRepositoryTopicsAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
