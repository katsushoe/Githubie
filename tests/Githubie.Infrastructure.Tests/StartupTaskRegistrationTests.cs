using System.Runtime.Versioning;
using System.Xml.Linq;
using FluentAssertions;
using Githubie.Infrastructure.Configuration;
using Xunit;

namespace Githubie.Infrastructure.Tests;

[SupportedOSPlatform("windows")]
public sealed class StartupTaskRegistrationTests
{
    private const string Command = "\"C:\\Program Files\\Githubie & Co\\bin\\Githubie.Server.exe\" --user-host --autostart";
    private const string Sid = "S-1-5-21-1-2-3-1001";
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

    [Fact]
    public void Create_WhenCommandIsQuoted_RoundTripsAndTargetsOnlyThatUser()
    {
        var xml = StartupTaskDefinition.Create(Command, Sid);

        StartupTaskDefinition.ReadCommand(xml).Should().Be(Command);
        var task = XDocument.Parse(xml).Root!;
        task.Descendants(Ns + "UserId").Select(item => item.Value).Should().Equal(Sid, Sid);
        task.Descendants(Ns + "RunLevel").Single().Value.Should().Be("LeastPrivilege");
        task.Descendants(Ns + "LogonType").Single().Value.Should().Be("InteractiveToken");
        task.Descendants(Ns + "ExecutionTimeLimit").Single().Value.Should().Be("PT0S");
        task.Descendants(Ns + "DisallowStartIfOnBatteries").Single().Value.Should().Be("false");
        task.Descendants(Ns + "StopIfGoingOnBatteries").Single().Value.Should().Be("false");
        task.Descendants(Ns + "MultipleInstancesPolicy").Single().Value.Should().Be("IgnoreNew");
    }

    [Theory]
    [InlineData("Githubie.Server.exe --user-host")]
    [InlineData("\"\" --user-host")]
    [InlineData("\"unterminated")]
    public void Create_WhenExecutableIsNotQuoted_Throws(string command)
    {
        var create = () => StartupTaskDefinition.Create(command, Sid);
        create.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("Settings")]
    [InlineData("LogonTrigger")]
    public void ReadCommand_WhenTaskOrTriggerIsDisabled_ReturnsNull(string element)
    {
        var task = XDocument.Parse(StartupTaskDefinition.Create(Command, Sid));
        task.Descendants(Ns + element).Single().AddFirst(new XElement(Ns + "Enabled", false));
        StartupTaskDefinition.ReadCommand(task.ToString()).Should().BeNull();
    }

    [Fact]
    public void Write_WhenLegacyEntryIsOwned_MovesItToTheTask()
    {
        var current = new FakeRegistration();
        var legacy = new FakeRegistration { Command = Command };
        var registration = new MigratingStartupRegistration(Command, current, legacy);

        registration.Read().Should().Be(Command);
        registration.Write(Command);

        current.Command.Should().Be(Command);
        legacy.Command.Should().BeNull();
    }

    [Fact]
    public void Write_WhenDisabled_RemovesTheTaskAndTheOwnedLegacyEntry()
    {
        var current = new FakeRegistration { Command = Command };
        var legacy = new FakeRegistration { Command = Command };

        new MigratingStartupRegistration(Command, current, legacy).Write(null);

        current.Command.Should().BeNull();
        legacy.Command.Should().BeNull();
    }

    [Fact]
    public void Write_WhenTaskCannotBeVerified_KeepsTheLegacyEntry()
    {
        var legacy = new FakeRegistration { Command = Command };
        var registration = new MigratingStartupRegistration(Command, new FakeRegistration { IgnoreWrites = true }, legacy);

        var write = () => registration.Write(Command);

        write.Should().Throw<IOException>();
        legacy.Command.Should().Be(Command);
    }

    [Fact]
    public void Write_WhenLegacyEntryBelongsToAnotherInstallation_PreservesIt()
    {
        var legacy = new FakeRegistration { Command = "foreign.exe" };

        new MigratingStartupRegistration(Command, new FakeRegistration(), legacy).Write(Command);

        legacy.Command.Should().Be("foreign.exe");
    }

    [Fact]
    public void ScheduledTask_WhenWrittenAndRemoved_ReadsBackFromTaskScheduler()
    {
        // 一意のタスク名を使い、製品のタスクには触れません。
        var registration = new ScheduledTaskStartupRegistration("Githubie.Test-" + Guid.NewGuid().ToString("N"));
        try
        {
            registration.Read().Should().BeNull();
            registration.Write(null);
            registration.Write(Command);
            registration.Read().Should().Be(Command);
            registration.Write(Command);
            registration.Read().Should().Be(Command);
        }
        finally { registration.Write(null); }
        registration.Read().Should().BeNull();
    }

    private sealed class FakeRegistration : IUserStartupRegistration
    {
        public string? Command { get; set; }
        public bool IgnoreWrites { get; init; }
        public string? Read() => Command;
        public void Write(string? command) { if (!IgnoreWrites) Command = command; }
    }
}
