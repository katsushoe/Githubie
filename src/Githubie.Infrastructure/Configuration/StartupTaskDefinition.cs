using System.Xml.Linq;

namespace Githubie.Infrastructure.Configuration;

/// <summary>ログオン起動タスクのXML定義と、起動コマンドとの相互変換です。</summary>
internal static class StartupTaskDefinition
{
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

    /// <param name="command">引用符で囲んだ実行ファイルの絶対パスと引数です。</param>
    /// <param name="userSid">起動対象のユーザーSIDです。</param>
    public static string Create(string command, string userSid)
    {
        var end = command.StartsWith('"') ? command.IndexOf('"', 1) : -1;
        if (end <= 1) throw new ArgumentException("The startup command must begin with a quoted executable path.", nameof(command));
        var executable = command[1..end];
        return new XDocument(new XElement(Ns + "Task", new XAttribute("version", "1.3"),
            new XElement(Ns + "RegistrationInfo",
                new XElement(Ns + "Description", "Starts the Githubie user host and tray at sign-in.")),
            new XElement(Ns + "Triggers",
                new XElement(Ns + "LogonTrigger", new XElement(Ns + "UserId", userSid))),
            new XElement(Ns + "Principals",
                new XElement(Ns + "Principal", new XAttribute("id", "Author"),
                    new XElement(Ns + "UserId", userSid),
                    new XElement(Ns + "LogonType", "InteractiveToken"),
                    new XElement(Ns + "RunLevel", "LeastPrivilege"))),
            // 既定値のままではバッテリー駆動時に起動せず、72時間で停止し、優先度も通常より下がります。
            new XElement(Ns + "Settings",
                new XElement(Ns + "MultipleInstancesPolicy", "IgnoreNew"),
                new XElement(Ns + "DisallowStartIfOnBatteries", false),
                new XElement(Ns + "StopIfGoingOnBatteries", false),
                new XElement(Ns + "IdleSettings",
                    new XElement(Ns + "StopOnIdleEnd", false),
                    new XElement(Ns + "RestartOnIdle", false)),
                new XElement(Ns + "ExecutionTimeLimit", "PT0S"),
                new XElement(Ns + "Priority", 5)),
            new XElement(Ns + "Actions", new XAttribute("Context", "Author"),
                new XElement(Ns + "Exec",
                    new XElement(Ns + "Command", executable),
                    new XElement(Ns + "Arguments", command[(end + 1)..].Trim()),
                    new XElement(Ns + "WorkingDirectory", Path.GetDirectoryName(executable)))))).ToString();
    }

    /// <summary>ログオン時に実際に起動する場合だけコマンドを返し、無効化されたタスクではnullを返します。</summary>
    public static string? ReadCommand(string definition)
    {
        var task = XDocument.Parse(definition).Root!;
        var enabled = IsEnabled(task.Element(Ns + "Settings"))
            && task.Elements(Ns + "Triggers").Elements(Ns + "LogonTrigger").Any(IsEnabled);
        var action = task.Element(Ns + "Actions")?.Element(Ns + "Exec");
        return enabled && action is not null
            ? $"\"{action.Element(Ns + "Command")?.Value.Trim('"')}\" {action.Element(Ns + "Arguments")?.Value}".TrimEnd()
            : null;
    }

    private static bool IsEnabled(XElement? element) => (bool?)element?.Element(Ns + "Enabled") ?? true;
}
