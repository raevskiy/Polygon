using System.Text.RegularExpressions;

namespace KopliSoft.Investigation
{
    /// <summary>
    /// Dialogue writes stage directions in angle brackets ("Guide: &lt;smiles&gt; Hello."). Shown as they are, they
    /// would be taken for rich-text tags; Format turns them into "(smiles)" between the given markup (e.g. italics),
    /// and leaves real rich-text tags such as &lt;b&gt; alone.
    /// </summary>
    public static class StageDirections
    {
        private static readonly Regex Angle = new Regex(@"<([^<>]*)>");
        private static readonly Regex RichTextTag = new Regex(@"^/?(b|i|u|s|br|size|color|material|quad|link)(=.*)?$", RegexOptions.IgnoreCase);

        public static string Format(string text, string open, string close)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }
            return Angle.Replace(text, match =>
            {
                var content = match.Groups[1].Value.Trim();
                return RichTextTag.IsMatch(content) ? match.Value : open + "(" + content + ")" + close;
            });
        }
    }
}
