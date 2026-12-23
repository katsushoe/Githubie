using System.Runtime.Versioning;
using System.Text.Json;
using Githubie.Application.Configuration;

namespace Githubie.Infrastructure.Configuration;

/// <summary>現在ユーザーのログオン起動を変更し、OSに保存した値を読み戻します。</summary>
[SupportedOSPlatform("windows")]
public sealed class UserAutostart
{
    private readonly string _preferencePath;
    private readonly string _command;
    private readonly IUserStartupRegistration _registration;

    public UserAutostart(string hostExecutablePath, string? preferencePath = null, IUserStartupRegistration? registration = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hostExecutablePath);
        _preferencePath = preferencePath ?? GithubieConfigurationPath.Resolve(null,
            Path.GetDirectoryName(Path.GetFullPath(hostExecutablePath))!);
        _command = $"\"{Path.GetFullPath(hostExecutablePath)}\" --user-host --autostart";
        _registration = registration ?? new MigratingStartupRegistration(_command,
            new ScheduledTaskStartupRegistration(), new RunKeyStartupRegistration());
    }

    public bool IsEnabled()
    {
        return string.Equals(_registration.Read(), _command, StringComparison.Ordinal);
    }

    public bool Initialize()
    {
        return ApplyRegistration(new UserHostSettingsStore(_preferencePath).Read().AutostartEnabled);
    }

    public bool SetEnabled(bool enabled)
        => SaveSettings(enabled, null);

    public UserHostOptions ReadSettings() => new UserHostSettingsStore(_preferencePath).Read();

    public string ConfigurationPath => _preferencePath;

    public bool SaveSettings(bool enabled, bool? startupUpdateEnabled)
    {
        using var preferenceLock = new FileStream(_preferencePath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        return SetEnabledCore(enabled, startupUpdateEnabled);
    }

    private bool SetEnabledCore(bool enabled, bool? startupUpdateEnabled)
    {
        var existing = _registration.Read();
        if (existing is not null && !string.Equals(existing, _command, StringComparison.Ordinal))
            throw new IOException("A different installation owns the Githubie startup entry.");
        var temporary = new UserHostSettingsStore(_preferencePath).PrepareDesktopSettings(enabled, startupUpdateEnabled);
        try
        {
            _registration.Write(enabled ? _command : null);
            if (IsEnabled() != enabled) throw new IOException("Startup registration could not be verified.");
            File.Replace(temporary, _preferencePath, null);
        }
        catch
        {
            _registration.Write(existing);
            throw;
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
        return enabled;
    }

    private bool ApplyRegistration(bool enabled)
    {
        var existing = _registration.Read();
        if (existing is not null && !string.Equals(existing, _command, StringComparison.Ordinal))
            throw new IOException("A different installation owns the Githubie startup entry.");
        try
        {
            _registration.Write(enabled ? _command : null);
            if (IsEnabled() != enabled) throw new IOException("Startup registration could not be verified.");
            return enabled;
        }
        catch { _registration.Write(existing); throw; }
    }
}
