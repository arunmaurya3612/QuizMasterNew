using System.Text.RegularExpressions;

namespace QuizMaster.Services;

public static class YouTubeUrlHelper
{
    private static readonly Regex VideoIdRegex = new(
        @"(?:youtube\.com/(?:watch\?(?:[^#]*&)?v=|embed/|shorts/|live/)|youtu\.be/|youtube\.com/youtu\.be/)([A-Za-z0-9_-]{11})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex BareIdRegex = new(
        @"^[A-Za-z0-9_-]{11}$",
        RegexOptions.Compiled);

    public static bool TryGetVideoId(string? value, out string videoId)
    {
        videoId = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var text = value.Trim();

        var match = VideoIdRegex.Match(text);
        if (match.Success)
        {
            videoId = match.Groups[1].Value;
            return true;
        }

        if (BareIdRegex.IsMatch(text))
        {
            videoId = text;
            return true;
        }

        return false;
    }

    public static string EmbedUrl(string videoId) =>
        $"https://www.youtube-nocookie.com/embed/{videoId}";

    public static string ThumbnailUrl(string videoId) =>
        $"https://img.youtube.com/vi/{videoId}/mqdefault.jpg";

    public static string WatchUrl(string videoId) =>
        $"https://www.youtube.com/watch?v={videoId}";
}
