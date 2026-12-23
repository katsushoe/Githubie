using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Principal;

namespace Githubie.Infrastructure.Configuration;

/// <summary>
/// 現在ユーザーのログオン時に起動するタスクを、タスクスケジューラへ登録します。
/// HKCUのRunと異なりExplorerを介さないため、サインイン時にExplorerが異常終了しても起動します。
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class ScheduledTaskStartupRegistration : IUserStartupRegistration
{
    private const int CreateOrUpdate = 6;
    private const int InteractiveToken = 3;
    private readonly string _userSid;
    private readonly string _taskName;

    public ScheduledTaskStartupRegistration(string taskNamePrefix = "Githubie.UserHost")
    {
        using var identity = WindowsIdentity.GetCurrent();
        _userSid = identity.User?.Value ?? throw new InvalidOperationException("The current user SID is unavailable.");
        // ルートフォルダーは全ユーザー共通のため、SIDで名前を分けます。
        _taskName = $"{taskNamePrefix}-{_userSid}";
    }

    public string? Read() => Execute(folder =>
    {
        string? definition = FindDefinition(folder);
        return definition is null ? null : StartupTaskDefinition.ReadCommand(definition);
    });

    public void Write(string? command) => Execute(folder =>
    {
        if (command is not null)
            folder.RegisterTask(_taskName, StartupTaskDefinition.Create(command, _userSid), CreateOrUpdate,
                null, null, InteractiveToken, null);
        else if (FindDefinition(folder) is not null)
            folder.DeleteTask(_taskName, 0);
        return null;
    });

    private string? FindDefinition(dynamic folder)
    {
        try { return (string)folder.GetTask(_taskName).Xml; }
        catch (FileNotFoundException) { return null; }
    }

    private static string? Execute(Func<dynamic, string?> action)
    {
        try
        {
            var type = Type.GetTypeFromProgID("Schedule.Service", throwOnError: true)!;
            dynamic service = Activator.CreateInstance(type)!;
            service.Connect();
            return action(service.GetFolder("\\"));
        }
        catch (COMException exception)
        {
            throw new IOException("Task Scheduler could not process the Githubie startup task.", exception);
        }
    }
}
