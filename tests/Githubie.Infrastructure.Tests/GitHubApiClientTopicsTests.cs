using System.Net;
using FluentAssertions;
using Githubie.Application.GitHub;
using Xunit;

namespace Githubie.Infrastructure.Tests;

public sealed partial class GitHubApiClientTests
{
    [Fact]
    public async Task GetRepositoryTopicsAsync_ReadsNames()
    {
        string? path = null;
        var client = CreateCapturingClient((request, _) =>
        {
            path = request.RequestUri!.PathAndQuery;
            return Json(HttpStatusCode.OK, """{"names":["csharp","mcp"]}""");
        });

        var result = await client.GetRepositoryTopicsAsync("repo-id", "owner", "repo", TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        path.Should().Be("/repos/owner/repo/topics");
        result.Value!.Topics.Should().Equal("csharp", "mcp");
    }

    [Theory]
    [InlineData("csharp,mcp")]
    [InlineData("")]
    public async Task ReplaceRepositoryTopicsAsync_PutsWholeList(string list)
    {
        var topics = list.Split(',', StringSplitOptions.RemoveEmptyEntries);
        HttpMethod? method = null;
        string? path = null;
        string? capturedBody = null;
        var client = CreateCapturingClient((request, body) =>
        {
            method = request.Method;
            path = request.RequestUri!.PathAndQuery;
            capturedBody = body;
            return Json(HttpStatusCode.OK, System.Text.Json.JsonSerializer.Serialize(new { names = topics }));
        });

        var result = await client.ReplaceRepositoryTopicsAsync("repo-id", "owner", "repo", topics, TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Topics.Should().Equal(topics);
        method.Should().Be(HttpMethod.Put);
        path.Should().Be("/repos/owner/repo/topics");
        using var json = System.Text.Json.JsonDocument.Parse(capturedBody!);
        json.RootElement.EnumerateObject().Should().ContainSingle();
        json.RootElement.GetProperty("names").EnumerateArray().Select(e => e.GetString()).Should().Equal(topics);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, GitHubError.TokenScopeMissing)]
    [InlineData(HttpStatusCode.NotFound, GitHubError.RepositoryNotFound)]
    [InlineData(HttpStatusCode.UnprocessableEntity, GitHubError.RepositoryTopicsInvalid)]
    public async Task ReplaceRepositoryTopicsAsync_ClassifiesErrors(HttpStatusCode status, GitHubError expected)
    {
        var client = CreateClient(_ => new HttpResponseMessage(status));

        var result = await client.ReplaceRepositoryTopicsAsync("repo-id", "owner", "repo", ["csharp"], TestContext.Current.CancellationToken);

        result.Error.Should().Be(expected);
    }

    [Fact]
    public async Task GetRepositoryTopicsAsync_MissingNames_IsInvalidResponse()
    {
        var client = CreateClient(_ => Json(HttpStatusCode.OK, "{}"));

        var result = await client.GetRepositoryTopicsAsync("repo-id", "owner", "repo", TestContext.Current.CancellationToken);

        result.Error.Should().Be(GitHubError.InvalidResponse);
    }
}
