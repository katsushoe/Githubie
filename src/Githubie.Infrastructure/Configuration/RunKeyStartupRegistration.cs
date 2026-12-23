using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Githubie.Infrastructure.Configuration;

/// <summary>2.2.7.0以前が使用したHKCUのRunエントリです。タスクへの移行と削除のためだけに使用します。</summary>
[SupportedOSPlatform("windows")]
internal sealed class RunKeyStartupRegistration : IUserStartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string EntryName = "Githubie.UserHost";

    public string? Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(EntryName) as string;
    }

    public void Write(string? command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
        if (command is null) key.DeleteValue(EntryName, throwOnMissingValue: false);
        else key.SetValue(EntryName, command, RegistryValueKind.String);
    }
}
