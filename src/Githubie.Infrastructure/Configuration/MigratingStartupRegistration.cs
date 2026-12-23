namespace Githubie.Infrastructure.Configuration;

/// <summary>
/// 起動登録を新方式へ保存し、同じインストール先の旧登録を取り除きます。
/// 旧登録は新方式の保存と読戻しが成功した後にだけ削除するため、移行に失敗しても自動起動は失われません。
/// </summary>
internal sealed class MigratingStartupRegistration(
    string ownedCommand, IUserStartupRegistration current, IUserStartupRegistration legacy) : IUserStartupRegistration
{
    public string? Read() => current.Read() ?? legacy.Read();

    public void Write(string? command)
    {
        current.Write(command);
        if (!string.Equals(current.Read(), command, StringComparison.Ordinal))
            throw new IOException("Startup registration could not be verified.");
        // 別のインストール先が所有する旧登録には触れません。
        if (string.Equals(legacy.Read(), ownedCommand, StringComparison.Ordinal)) legacy.Write(null);
    }
}
