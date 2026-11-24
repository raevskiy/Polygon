using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;

namespace KopliSoft.Investigation
{
    public class NewspaperDefinition
    {
        public string id;
        // Display title, e.g. "The Morning Post".
        public string title;
        // One line for the writer: who publishes it, where, how often. Never shown.
        public string description;
        // Optional line printed under the title, e.g. "Daily newspaper. Published every morning except Monday."
        public string masthead;
        // Optional price printed next to the date, e.g. "Price 5 pence".
        public string price;
    }

    /// <summary>
    /// What an article is, which decides how the reader lays it out.
    /// </summary>
    public static class ArticleKind
    {
        // A story with a headline (the default).
        public const string Article = "article";
        // A short item, run in with its headline.
        public const string Brief = "brief";
        // An official or public notice: announcements, timetables, programmes.
        public const string Notice = "notice";
        // A boxed advertisement.
        public const string Ad = "ad";

        public static readonly string[] All = { Article, Brief, Notice, Ad };
    }

    public class ArticleDefinition
    {
        public string id;
        // ArticleKind; empty means an article.
        public string kind;
        // Optional page section, printed as a heading when it changes, e.g. "Abroad".
        public string section;
        public string headline;
        // Optional second, smaller headline.
        public string subheadline;
        // Optional place and source line before the text, e.g. "LONDON, 3 May. (By telegraph.)"
        public string dateline;
        // Optional author or signature printed after the text.
        public string byline;
        // Optional full text; paragraphs are separated by a blank line.
        // Without it the article is only a headline in the issue's contents.
        public string text;
        // Optional caption of a photo printed with the article.
        public string photo;
        // Optional note the player can write down while reading the article (must exist in the case file).
        public string note;
        // For the writer only, never shown (open questions, links to the story bible).
        public string authorNote;
    }

    public static class ArticleText
    {
        /// <summary>
        /// The paragraphs of an article's text, trimmed, without empty ones.
        /// </summary>
        public static IEnumerable<string> Paragraphs(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return Enumerable.Empty<string>();
            }
            return text.Replace("\r\n", "\n").Split(new[] { "\n\n" }, StringSplitOptions.None)
                .Select(p => p.Trim()).Where(p => p.Length > 0);
        }
    }

    public class IssueDefinition
    {
        // Id of a NewspaperDefinition.
        public string paper;
        // yyyy-MM-dd
        public string date;
        public int? number;
        public List<ArticleDefinition> articles = new List<ArticleDefinition>();

        public DateTime Date
        {
            get { return DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture); }
        }
    }

    /// <summary>
    /// Back issues of newspapers that can be read in the game (archive_*.json next to the case file).
    /// </summary>
    public class NewspaperArchive
    {
        public List<NewspaperDefinition> papers = new List<NewspaperDefinition>();
        public List<IssueDefinition> issues = new List<IssueDefinition>();
        // If set, replaces the case's forbiddenWords for the archive: real news may have to name what the story does not.
        public List<string> forbiddenWords;

        public static NewspaperArchive FromJson(string json)
        {
            return JsonConvert.DeserializeObject<NewspaperArchive>(json);
        }

        public NewspaperDefinition FindPaper(string id)
        {
            return papers.FirstOrDefault(p => p.id == id);
        }

        public IssueDefinition FindIssue(string paper, DateTime date)
        {
            return issues.FirstOrDefault(i => i.paper == paper && IsDate(i.date) && i.Date == date.Date);
        }

        /// <summary>
        /// Issues of all papers published on the given day, in the order of the papers list.
        /// </summary>
        public IEnumerable<IssueDefinition> IssuesOn(DateTime date)
        {
            return issues.Where(i => IsDate(i.date) && i.Date == date.Date)
                .OrderBy(i => papers.FindIndex(p => p.id == i.paper));
        }

        /// <summary>
        /// Days with at least one issue, oldest first.
        /// </summary>
        public IEnumerable<DateTime> Dates
        {
            get { return issues.Where(i => IsDate(i.date)).Select(i => i.Date).Distinct().OrderBy(d => d); }
        }

        public IEnumerable<ArticleDefinition> Articles
        {
            get { return issues.SelectMany(i => i.articles); }
        }

        /// <summary>
        /// Ids of the case notes that can be written down from articles, so the case validator knows they are obtainable.
        /// </summary>
        public IEnumerable<string> NoteIds
        {
            get { return Articles.Where(a => !string.IsNullOrEmpty(a.note)).Select(a => a.note).Distinct(); }
        }

        /// <summary>
        /// The note the player gets by writing the article down: its case note if it has one, otherwise a clipping
        /// with the article's id. Null for an article without text.
        /// </summary>
        public static string NoteIdOf(ArticleDefinition article)
        {
            if (!string.IsNullOrEmpty(article.note))
            {
                return article.note;
            }
            return string.IsNullOrWhiteSpace(article.text) ? null : article.id;
        }

        /// <summary>
        /// How a note from a newspaper names its source, e.g. "The Morning Post, 3 May 1936".
        /// Case notes taken from an article should use the same form, so clues look like any other clipping.
        /// </summary>
        public string SourceOf(IssueDefinition issue)
        {
            var paper = FindPaper(issue.paper);
            var title = paper != null ? paper.title : issue.paper;
            return IsDate(issue.date) ? title + ", " + issue.Date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture) : title;
        }

        /// <summary>
        /// Notes for every article with text that gives no case note: anything in the papers can be written down,
        /// and the notebook does not tell the player which of it matters. Add them to the case with CaseDefinition.AddNotes.
        /// </summary>
        public IEnumerable<NoteDefinition> ClippingNotes()
        {
            foreach (var issue in issues)
            {
                foreach (var article in issue.articles.Where(a => string.IsNullOrEmpty(a.note) && NoteIdOf(a) != null))
                {
                    yield return ClippingOf(issue, article);
                }
            }
        }

        /// <summary>
        /// The note written down from an article: the headline, the first paragraph and the paper with the date.
        /// A case note given by an article should read exactly the same (the validator checks it).
        /// </summary>
        public NoteDefinition ClippingOf(IssueDefinition issue, ArticleDefinition article)
        {
            return new NoteDefinition
            {
                id = NoteIdOf(article),
                title = string.IsNullOrWhiteSpace(article.headline) ? "Advertisement" : article.headline,
                text = ArticleText.Paragraphs(article.text).FirstOrDefault(),
                kind = "document",
                source = SourceOf(issue)
            };
        }

        internal static bool IsDate(string value)
        {
            DateTime parsed;
            return value != null && DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed);
        }
    }

    /// <summary>
    /// Checks an archive: ids, dates, references to papers and notes, forbidden words of the case.
    /// </summary>
    public static class NewspaperArchiveValidator
    {
        public static List<ValidationIssue> Validate(NewspaperArchive archive, CaseDefinition definition)
        {
            var issues = new List<ValidationIssue>();
            var words = archive.forbiddenWords ?? (definition != null ? definition.forbiddenWords : null) ?? new List<string>();

            CaseValidator.CheckIds(archive.papers.Select(p => p.id), "paper", issues);
            CaseValidator.CheckIds(archive.Articles.Select(a => a.id), "article", issues);

            foreach (var paper in archive.papers)
            {
                var where = "paper " + paper.id;
                CaseValidator.RequireText(paper.title, where, "title", issues);
                CaseValidator.CheckWords(where, words, issues, paper.title, paper.description, paper.masthead, paper.price);
            }

            foreach (var issue in archive.issues)
            {
                var where = "issue " + issue.paper + " " + issue.date;
                CaseValidator.CheckRef(archive.FindPaper(issue.paper) != null, where, "paper", issue.paper, issues);
                if (!NewspaperArchive.IsDate(issue.date))
                {
                    issues.Add(CaseValidator.Error(where, "date must be yyyy-MM-dd"));
                }
                if (issue.articles.Count == 0)
                {
                    issues.Add(CaseValidator.Error(where, "has no articles"));
                }
                foreach (var article in issue.articles)
                {
                    var at = "article " + article.id;
                    if (!string.IsNullOrEmpty(article.kind) && !ArticleKind.All.Contains(article.kind))
                    {
                        issues.Add(CaseValidator.Error(at, "unknown kind '" + article.kind + "' (" + string.Join(", ", ArticleKind.All) + ")"));
                    }
                    if (article.kind == ArticleKind.Ad)
                    {
                        CaseValidator.RequireText(article.text, at, "text", issues);
                    }
                    else
                    {
                        CaseValidator.RequireText(article.headline, at, "headline", issues);
                    }
                    CaseValidator.CheckWords(at, words, issues, article.section, article.headline, article.subheadline,
                        article.dateline, article.byline, article.text, article.photo);
                    if (string.IsNullOrEmpty(article.note) && definition != null && definition.FindNote(article.id) != null)
                    {
                        issues.Add(CaseValidator.Error(at, "its id is also a note id in the case file (writing the article down would give that note)"));
                    }
                    if (!string.IsNullOrEmpty(article.note))
                    {
                        var note = definition != null ? definition.FindNote(article.note) : null;
                        CaseValidator.CheckRef(note != null, at, "note", article.note, issues);
                        var clipping = archive.ClippingOf(issue, article);
                        if (note != null && (note.title != clipping.title || note.text != clipping.text || note.source != clipping.source
                            || note.kind != clipping.kind))
                        {
                            issues.Add(CaseValidator.Warning(at, "note " + note.id + " should read like the clipping of any other article"
                                + " (kind document, the headline as title, the first paragraph as text, source '" + clipping.source
                                + "'), so it does not stand out in the notebook"));
                        }
                        if (string.IsNullOrWhiteSpace(article.text))
                        {
                            issues.Add(CaseValidator.Error(at, "gives a note but has no text to read"));
                        }
                    }
                }
            }

            foreach (var group in archive.issues.GroupBy(i => i.paper + " " + i.date).Where(g => g.Count() > 1))
            {
                issues.Add(CaseValidator.Error("issue " + group.Key, "is defined " + group.Count() + " times"));
            }
            return issues;
        }
    }
}
