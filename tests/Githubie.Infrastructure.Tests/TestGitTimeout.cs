using Githubie.Application.Git;

namespace Githubie.Infrastructure.Tests;

/// <summary>
/// テストの準備・検証で直接起動するgit 1回あたりの打ち切り時間です。
/// 実gitを多数回起動するテストを並列実行するとCPUが飽和し、1回のgitが15秒を超えて不定期に失敗していたため、
/// 製品側のローカル操作（GitCommandClientの30秒）より長くしています。正常時の所要時間には影響しません。
/// </summary>
internal static class TestGitTimeout
{
    public static readonly TimeSpan Value = TimeSpan.FromSeconds(60);

    /// <summary>リモートとやり取りするgitの打ち切り時間です。製品側の通信操作（GitCommandClientの120秒）と同じです。</summary>
    public static readonly TimeSpan Network = TimeSpan.FromSeconds(120);

    /// <summary>実行するgitコマンドに応じた打ち切り時間を返します。</summary>
    public static TimeSpan For(IReadOnlyList<string> arguments) =>
        arguments.Count > 0 && arguments[0] is ("push" or "fetch" or "ls-remote") ? Network : Value;

    /// <summary>失敗したgitコマンド・失敗種別・終了コード・標準エラーを、テストの失敗メッセージ用に整形します。</summary>
    public static string Describe(IReadOnlyList<string> arguments, GitCommandResult result) =>
        $"git {string.Join(' ', arguments)} should succeed (failure: {result.Failure}, exit: {result.ExitCode}, limit: {For(arguments).TotalSeconds}s, stderr: {result.StandardError})";
}
