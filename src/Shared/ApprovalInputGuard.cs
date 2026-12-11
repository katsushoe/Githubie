using System.Diagnostics;

namespace Githubie.Desktop;

/// <summary>
/// 承認画面が前面に出た直後の入力を受け付けない期間を判定します。
/// 別のアプリで入力中だったEnter・Space・Escが、前面を取った承認画面へ入って
/// 意図しない承認・拒否にならないようにするためのものです。
/// </summary>
internal sealed class ApprovalInputGuard
{
    /// <summary>表示してから承認・拒否を受け付けるまでの時間です。</summary>
    public static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(1500);

    private readonly Func<long> _timestamp;
    private long? _shownAt;

    public ApprovalInputGuard() : this(Stopwatch.GetTimestamp) { }

    internal ApprovalInputGuard(Func<long> timestamp) => _timestamp = timestamp;

    /// <summary>画面を前面に出した時刻を記録します。最初の呼出しだけが有効です。</summary>
    public void MarkShown() => _shownAt ??= _timestamp();

    /// <summary>表示後、<see cref="Delay"/>が経過していればtrueを返します。表示前は常にfalseです。</summary>
    public bool AcceptsInput =>
        _shownAt is { } shownAt && Stopwatch.GetElapsedTime(shownAt, _timestamp()) >= Delay;
}
