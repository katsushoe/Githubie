namespace Githubie.Infrastructure.Tests;

/// <summary>
/// テストの準備・検証で直接起動するgit 1回あたりの打ち切り時間です。
/// 実gitを多数回起動するテストを並列実行するとCPUが飽和し、1回のgitが15秒を超えて不定期に失敗していたため、
/// 製品側のローカル操作（GitCommandClientの30秒）より長くしています。正常時の所要時間には影響しません。
/// </summary>
internal static class TestGitTimeout
{
    public static readonly TimeSpan Value = TimeSpan.FromSeconds(60);
}
