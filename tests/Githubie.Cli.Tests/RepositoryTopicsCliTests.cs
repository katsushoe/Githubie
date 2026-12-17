using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace Githubie.Cli.Tests;

public sealed class RepositoryTopicsCliTests
{
    [Fact]
    public void Get_CallsTopicsGetTool()
    {
        var (method, parameters) = UserHostCli.ParseMcpCommand(["repo", "topics", "get", "sample"]);
        method.Should().Be("tools/call");
        var json = JsonSerializer.SerializeToElement(parameters);
        json.GetProperty("name").GetString().Should().Be("github_repository_topics_get");
        json.GetProperty("arguments").GetProperty("repository").GetString().Should().Be("sample");
    }

    [Fact]
    public void Update_SendsAllTopicsInOrder()
    {
        var (_, parameters) = UserHostCli.ParseMcpCommand(["repo", "topics", "update", "sample", "csharp", "mcp"]);
        var json = JsonSerializer.SerializeToElement(parameters);
        json.GetProperty("name").GetString().Should().Be("github_repository_topics_update");
        json.GetProperty("arguments").GetProperty("topics").EnumerateArray().Select(e => e.GetString()).Should().Equal("csharp", "mcp");
    }

    [Fact]
    public void Update_ClearSendsEmptyList()
    {
        var (_, parameters) = UserHostCli.ParseMcpCommand(["repo", "topics", "update", "sample", "--clear"]);
        var json = JsonSerializer.SerializeToElement(parameters);
        json.GetProperty("arguments").GetProperty("topics").GetArrayLength().Should().Be(0);
    }

    [Theory]
    [InlineData("repo topics update sample")]
    [InlineData("repo topics update sample csharp --clear")]
    public void Update_WithoutTopicsOrMixedClear_IsRejected(string line) =>
        FluentActions.Invoking(() => UserHostCli.ParseMcpCommand(line.Split(' '))).Should().Throw<ArgumentException>();
}
