using System.Drawing;
using Githubie.Desktop;
using Xunit;

namespace Githubie.Server.Tests;

public sealed class UserHostTrayIconsTests
{
    [Theory]
    [InlineData("Stopped", 150, 150, 150)]
    [InlineData("Starting", 150, 150, 150)]
    [InlineData("Running", 40, 190, 70)]
    [InlineData("Stopping", 150, 150, 150)]
    public void ColorFor_State_UsesSharedLampColors(string state, int red, int green, int blue)
    {
        Assert.Equal(Color.FromArgb(red, green, blue).ToArgb(), UserHostStatusLed.ColorFor(Enum.Parse<UserHostServerState>(state)).ToArgb());
    }

    [Theory]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(24)]
    [InlineData(32)]
    public void LampBounds_IconSize_StaysInBottomRightCornerAndRemainsVisible(int size)
    {
        var bounds = UserHostTrayIcons.LampBounds(new Size(size, size));

        Assert.True(bounds.Width >= 7f);
        Assert.Equal(bounds.Width, bounds.Height);
        Assert.Equal(size, bounds.Right);
        Assert.Equal(size, bounds.Bottom);
        Assert.True(bounds.Left >= size / 2f);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    public void DrawWithLamp_BaseIcon_PaintsLampAndKeepsTopLeftPixels(int size)
    {
        using var baseIcon = new Icon(ApplicationIcon.Default, new Size(size, size));
        using var plain = new Bitmap(size, size);
        using (var graphics = Graphics.FromImage(plain))
            graphics.DrawIcon(baseIcon, new Rectangle(0, 0, size, size));

        using var lamp = UserHostTrayIcons.DrawWithLamp(baseIcon, UserHostStatusLed.Running);

        var bounds = UserHostTrayIcons.LampBounds(new Size(size, size));
        var center = lamp.GetPixel((int)(bounds.Left + bounds.Width / 2), (int)(bounds.Top + bounds.Height / 2));
        AssertClose(UserHostStatusLed.Running, center);
        var rim = lamp.GetPixel((int)(bounds.Left + bounds.Width / 2), (int)(bounds.Top + Math.Max(1f, bounds.Width / 7f) / 2));
        Assert.True(rim.R > 200 && rim.G > 200 && rim.B > 200, $"rim {rim}");
        Assert.Equal(plain.GetPixel(1, 1).ToArgb(), lamp.GetPixel(1, 1).ToArgb());
    }

    [Fact]
    public void For_ServerState_ReturnsGreenOnlyWhileRunning()
    {
        using var icons = new UserHostTrayIcons(ApplicationIcon.Tray);

        Assert.Same(icons.For(UserHostServerState.Stopped), icons.For(UserHostServerState.Starting));
        Assert.Same(icons.For(UserHostServerState.Stopped), icons.For(UserHostServerState.Stopping));
        Assert.NotSame(icons.For(UserHostServerState.Stopped), icons.For(UserHostServerState.Running));
        Assert.Equal(ApplicationIcon.Tray.Size, icons.For(UserHostServerState.Running).Size);
        AssertLampColor(icons.For(UserHostServerState.Running), UserHostStatusLed.Running);
        AssertLampColor(icons.For(UserHostServerState.Stopped), UserHostStatusLed.Stopped);
    }

    [Fact]
    public void Dispose_CachedIcons_LeavesBaseIconUsable()
    {
        var icons = new UserHostTrayIcons(ApplicationIcon.Tray);

        icons.Dispose();

        using var bitmap = ApplicationIcon.Tray.ToBitmap();
        Assert.Equal(ApplicationIcon.Tray.Size, bitmap.Size);
    }

    private static void AssertLampColor(Icon icon, Color expected)
    {
        using var bitmap = icon.ToBitmap();
        var bounds = UserHostTrayIcons.LampBounds(bitmap.Size);
        AssertClose(expected, bitmap.GetPixel((int)(bounds.Left + bounds.Width / 2), (int)(bounds.Top + bounds.Height / 2)));
    }

    private static void AssertClose(Color expected, Color actual)
    {
        Assert.True(Math.Abs(expected.R - actual.R) <= 8 && Math.Abs(expected.G - actual.G) <= 8
            && Math.Abs(expected.B - actual.B) <= 8 && actual.A > 240, $"expected {expected}, actual {actual}");
    }
}
