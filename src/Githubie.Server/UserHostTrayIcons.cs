using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Githubie.Server;

/// <summary>
/// サーバー状態ランプの色。Itoguruma・Moyai・Kotodamaのトレイと同じ値を使います。
/// </summary>
internal static class UserHostStatusLed
{
    internal static readonly Color Running = Color.FromArgb(40, 190, 70);
    internal static readonly Color Stopped = Color.FromArgb(150, 150, 150);

    // 起動処理中・停止処理中はHTTPサーバーが使えないため停止と同じ色にします。
    internal static Color ColorFor(UserHostServerState state) =>
        state == UserHostServerState.Running ? Running : Stopped;

    internal static Bitmap CreateMenuImage(Color color)
    {
        var image = new Bitmap(16, 16);
        using var graphics = Graphics.FromImage(image);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(color);
        graphics.FillEllipse(brush, 2, 2, 12, 12);
        return image;
    }
}

/// <summary>
/// 右下に状態ランプを重ねたトレイアイコンを状態ごとに保持します。返すアイコンは共有のため呼び出し側で破棄しません。
/// </summary>
internal sealed class UserHostTrayIcons : IDisposable
{
    private readonly Icon _running;
    private readonly Icon _stopped;

    public UserHostTrayIcons(Icon baseIcon)
    {
        _running = WithLamp(baseIcon, UserHostStatusLed.Running);
        _stopped = WithLamp(baseIcon, UserHostStatusLed.Stopped);
    }

    internal Icon For(UserHostServerState state) => state == UserHostServerState.Running ? _running : _stopped;

    internal static RectangleF LampBounds(Size size)
    {
        var diameter = Math.Max(7f, size.Width * 0.5f);
        return new RectangleF(size.Width - diameter, size.Height - diameter, diameter, diameter);
    }

    internal static Bitmap DrawWithLamp(Icon baseIcon, Color color)
    {
        var size = baseIcon.Size;
        var bitmap = new Bitmap(size.Width, size.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        graphics.DrawIcon(baseIcon, new Rectangle(Point.Empty, size));
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var area = LampBounds(size);
        using (var ring = new SolidBrush(Color.White)) graphics.FillEllipse(ring, area);
        var border = Math.Max(1f, area.Width / 7f);
        area.Inflate(-border, -border);
        using (var fill = new SolidBrush(color)) graphics.FillEllipse(fill, area);
        return bitmap;
    }

    private static Icon WithLamp(Icon baseIcon, Color color)
    {
        using var bitmap = DrawWithLamp(baseIcon, color);
        var handle = bitmap.GetHicon();
        try
        {
            using var temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally { NativeMethods.DestroyIcon(handle); }
    }

    public void Dispose()
    {
        _running.Dispose();
        _stopped.Dispose();
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DestroyIcon(IntPtr handle);
    }
}
