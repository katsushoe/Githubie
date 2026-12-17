namespace Githubie.Application.GitHub;

/// <summary>
/// GitHubのRepository Topicsの制約を、GitHubへ送る前に検査します。
/// 各Topicは英小文字・数字・ハイフンだけで、先頭は英小文字か数字、50文字以下です。一覧は20件以下で、重複を含めません。
/// </summary>
public static class GitHubRepositoryTopicRules
{
    public const int MaxTopics = 20;
    public const int MaxLength = 50;

    /// <summary>不正な場合は、Topicの値を含めない理由を返します。</summary>
    public static bool IsValid(IReadOnlyList<string>? topics, out string? reason)
    {
        reason = null;
        if (topics is null)
        {
            reason = "Topics must be an array; use an empty array to remove all topics.";
            return false;
        }
        if (topics.Count > MaxTopics)
        {
            reason = $"At most {MaxTopics} topics are allowed.";
            return false;
        }
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < topics.Count; i++)
        {
            var topic = topics[i];
            if (!IsValidTopic(topic))
            {
                reason = $"Topic at index {i} must be 1-{MaxLength} characters of lowercase letters, digits or hyphens, starting with a letter or digit.";
                return false;
            }
            if (!seen.Add(topic))
            {
                reason = $"Topic at index {i} is a duplicate.";
                return false;
            }
        }
        return true;
    }

    private static bool IsValidTopic(string? topic)
    {
        if (string.IsNullOrEmpty(topic) || topic.Length > MaxLength) return false;
        if (!IsLowerAlphanumeric(topic[0])) return false;
        foreach (var c in topic)
            if (!IsLowerAlphanumeric(c) && c != '-') return false;
        return true;
    }

    private static bool IsLowerAlphanumeric(char c) => c is >= 'a' and <= 'z' or >= '0' and <= '9';
}
