using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KopliSoft.Investigation;
using KopliSoft.SceneControl;
using UnityEngine;

namespace KopliSoft.Dialogue
{
    /// <summary>
    /// Temporary IMGUI reader for the newspaper archive (archive_*.json): issues by date on the left, the chosen issue
    /// on the right. Opened from ink with ~ read_newspapers("yyyy-MM-dd") (or "" to continue where the player stopped),
    /// once the conversation that asked for it has ended.
    /// </summary>
    public class NewspaperReaderWindow : MonoBehaviour
    {
        public static NewspaperReaderWindow Instance { get; private set; }

        public static bool IsOpen
        {
            get { return Instance != null && Instance.open; }
        }

        // English month and day names.
        private static readonly CultureInfo English = CultureInfo.InvariantCulture;

        private NewspaperArchive archive;
        private bool open;
        private string pendingDate;
        private IssueDefinition issue;
        private Vector2 issuesScroll;
        private Vector2 pageScroll;
        // The article the player tried to write down and what came of it.
        private string feedbackArticle;
        private string feedback;

        private const float ColumnWidth = 760;

        private GUIStyle paperTitle;
        private GUIStyle dateLine;
        private GUIStyle headline;
        private GUIStyle subheadline;
        private GUIStyle noticeHeadline;
        private GUIStyle sectionHeading;
        private GUIStyle adHeadline;
        private GUIStyle adBody;
        private GUIStyle body;
        private GUIStyle small;
        private GUIStyle caption;
        private GUIStyle byline;
        private GUIStyle month;
        private int stylesForHeight;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("Found multiple newspaper readers in the scene");
            }
            Instance = this;
        }

        // The manager loads the archive in its Awake.
        void Start()
        {
            var manager = InvestigationManager.Instance;
            archive = manager != null ? manager.Archive : null;
            if (archive == null)
            {
                Debug.LogError("NewspaperReaderWindow: the InvestigationManager has no archive json");
                enabled = false;
            }
        }

        void OnDisable()
        {
            if (open)
            {
                Close();
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Opens the reader at the first issue of the given day ("yyyy-MM-dd"; empty: the last issue read)
        /// as soon as no conversation runs and the screen is clear.
        /// </summary>
        public static void Request(string date)
        {
            if (Instance == null || !Instance.enabled)
            {
                Debug.LogWarning("Ink: read_newspapers has no NewspaperReaderWindow in the scene");
                return;
            }
            Instance.pendingDate = date ?? "";
        }

        void Update()
        {
            if (pendingDate == null || open)
            {
                return;
            }
            var runner = InkDialogueRunner.Instance;
            if (ScreenFader.IsFading || (runner != null && runner.IsRunning))
            {
                return;
            }
            Open(pendingDate);
            pendingDate = null;
        }

        private void Open(string date)
        {
            DateTime day;
            if (DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day))
            {
                var found = archive.IssuesOn(day).FirstOrDefault();
                if (found == null)
                {
                    Debug.LogWarning("Ink: read_newspapers('" + date + "'): no issue on that day in the archive");
                }
                else if (found != issue)
                {
                    Select(found);
                }
            }
            else if (!string.IsNullOrEmpty(date))
            {
                Debug.LogWarning("Ink: read_newspapers('" + date + "'): the date must be yyyy-MM-dd");
            }
            open = true;
            ModalUI.Open();
        }

        private void Close()
        {
            open = false;
            ModalUI.Close();
        }

        private void Select(IssueDefinition selected)
        {
            issue = selected;
            pageScroll = Vector2.zero;
            feedbackArticle = null;
        }

        void OnGUI()
        {
            if (!open)
            {
                return;
            }
            PrepareStyles();

            var width = Mathf.Min(1200, Screen.width - 40);
            var area = new Rect((Screen.width - width) / 2, 20, width, Screen.height - 40);
            GUILayout.BeginArea(area, GUI.skin.box);

            GUILayout.BeginHorizontal();
            GUILayout.Label("<b>Newspaper archive</b>", month);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close", GUILayout.Width(100)))
            {
                Close();
                GUIUtility.ExitGUI();
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            IssueList(Mathf.Min(320, width * 0.3f));
            Page();
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        private void IssueList(float width)
        {
            issuesScroll = GUILayout.BeginScrollView(issuesScroll, GUILayout.Width(width));
            var currentMonth = "";
            foreach (var day in archive.Dates)
            {
                var monthName = day.ToString("MMMM yyyy", English);
                if (monthName != currentMonth)
                {
                    currentMonth = monthName;
                    GUILayout.Space(6);
                    GUILayout.Label("<b>" + monthName + "</b>", month);
                }
                foreach (var dayIssue in archive.IssuesOn(day))
                {
                    var paper = archive.FindPaper(dayIssue.paper);
                    var label = (dayIssue == issue ? "> " : "") + day.ToString("ddd d", English) + "  " + (paper != null ? paper.title : dayIssue.paper);
                    if (GUILayout.Button(label, GUI.skin.label))
                    {
                        Select(dayIssue);
                        // The page below changes, so this pass of the GUI must not go on with the old layout.
                        GUIUtility.ExitGUI();
                    }
                }
            }
            GUILayout.EndScrollView();
        }

        private void Page()
        {
            pageScroll = GUILayout.BeginScrollView(pageScroll);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            // A newspaper column: lines of a readable length, centred in the page.
            GUILayout.BeginVertical(GUILayout.MaxWidth(ColumnWidth));
            if (issue == null)
            {
                GUILayout.Label("<i>Choose an issue on the left.</i>", body);
            }
            else
            {
                Masthead();
                string section = null;
                foreach (var article in issue.articles)
                {
                    if (!string.IsNullOrEmpty(article.section) && article.section != section)
                    {
                        section = article.section;
                        GUILayout.Space(18);
                        GUILayout.Label("- " + section.ToUpperInvariant() + " -", sectionHeading);
                    }
                    GUILayout.Space(article.kind == ArticleKind.Brief ? 6 : 14);
                    Article(article);
                }
            }
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
        }

        private void Masthead()
        {
            var paper = archive.FindPaper(issue.paper);
            GUILayout.Label(paper != null ? paper.title : issue.paper, paperTitle);
            if (paper != null && !string.IsNullOrEmpty(paper.masthead))
            {
                GUILayout.Label(paper.masthead, dateLine);
            }
            Rule();
            GUILayout.BeginHorizontal();
            GUILayout.Label(issue.number.HasValue ? "No. " + issue.number.Value : "", small);
            GUILayout.FlexibleSpace();
            GUILayout.Label(issue.Date.ToString("dddd, d MMMM yyyy", English), small);
            GUILayout.FlexibleSpace();
            GUILayout.Label(paper != null && paper.price != null ? paper.price : "", small);
            GUILayout.EndHorizontal();
            Rule();
        }

        private void Article(ArticleDefinition article)
        {
            if (article.kind == ArticleKind.Ad)
            {
                GUILayout.BeginVertical(GUI.skin.box);
                if (!string.IsNullOrEmpty(article.headline))
                {
                    GUILayout.Label(article.headline, adHeadline);
                }
                foreach (var paragraph in ArticleText.Paragraphs(article.text))
                {
                    GUILayout.Label(paragraph, adBody);
                }
                GUILayout.EndVertical();
                WriteDownRow(article);
                return;
            }

            var paragraphs = ArticleText.Paragraphs(article.text).ToList();
            if (article.kind == ArticleKind.Brief)
            {
                // The headline runs into the first paragraph.
                var first = paragraphs.Count > 0 ? " " + paragraphs[0] : "";
                GUILayout.Label("<b>" + article.headline + ".</b>" + first, body);
                paragraphs = paragraphs.Skip(1).ToList();
            }
            else
            {
                GUILayout.Label(article.headline, article.kind == ArticleKind.Notice ? noticeHeadline : headline);
                if (!string.IsNullOrEmpty(article.subheadline))
                {
                    GUILayout.Label(article.subheadline, subheadline);
                }
            }
            if (!string.IsNullOrEmpty(article.photo))
            {
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label("[Photo]  " + article.photo, caption);
                GUILayout.EndVertical();
            }
            for (int i = 0; i < paragraphs.Count; i++)
            {
                var text = i == 0 && !string.IsNullOrEmpty(article.dateline) ? "<i>" + article.dateline + "</i> " + paragraphs[i] : paragraphs[i];
                GUILayout.Label(text, body);
            }
            if (!string.IsNullOrEmpty(article.byline))
            {
                GUILayout.Label(article.byline, byline);
            }
            WriteDownRow(article);
        }

        private void Rule()
        {
            GUILayout.Box(GUIContent.none, GUILayout.ExpandWidth(true), GUILayout.Height(2));
        }

        // Every article with text can be written down, as a clue or as a clipping that leads nowhere,
        // and nothing tells the player which is which.
        private void WriteDownRow(ArticleDefinition article)
        {
            var caseFile = InvestigationManager.Instance != null ? InvestigationManager.Instance.CaseFile : null;
            var noteId = NewspaperArchive.NoteIdOf(article);
            if (noteId == null)
            {
                return;
            }
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (feedbackArticle == article.id)
            {
                GUILayout.Label("<i>" + feedback + "</i>", caption);
            }
            else if (caseFile != null && caseFile.HasNote(noteId))
            {
                GUILayout.Label("<i>In the notebook</i>", caption);
            }
            else if (caseFile != null && GUILayout.Button("Write it down", GUILayout.Width(140)))
            {
                feedbackArticle = article.id;
                caseFile.AddNote(noteId);
                feedback = "Written down.";
                GUIUtility.ExitGUI();
            }
            GUILayout.EndHorizontal();
        }

        private void PrepareStyles()
        {
            if (body != null && stylesForHeight == Screen.height)
            {
                return;
            }
            stylesForHeight = Screen.height;
            var size = Mathf.Max(14, Screen.height / 52);
            Func<float, int> scaled = factor => Mathf.RoundToInt(size * factor);

            body = new GUIStyle(GUI.skin.label) { fontSize = size, wordWrap = true, richText = true, margin = new RectOffset(4, 4, 2, 6) };
            small = new GUIStyle(body) { fontSize = scaled(0.85f), wordWrap = false };
            caption = new GUIStyle(body) { fontStyle = FontStyle.Italic, fontSize = scaled(0.9f) };
            byline = new GUIStyle(caption) { alignment = TextAnchor.MiddleRight };
            headline = new GUIStyle(body) { fontStyle = FontStyle.Bold, fontSize = scaled(1.45f), alignment = TextAnchor.MiddleCenter };
            subheadline = new GUIStyle(body) { fontStyle = FontStyle.BoldAndItalic, fontSize = scaled(1.05f), alignment = TextAnchor.MiddleCenter };
            noticeHeadline = new GUIStyle(body) { fontStyle = FontStyle.Bold, fontSize = scaled(1.1f), alignment = TextAnchor.MiddleCenter };
            sectionHeading = new GUIStyle(body) { fontStyle = FontStyle.Bold, fontSize = scaled(0.95f), alignment = TextAnchor.MiddleCenter };
            adHeadline = new GUIStyle(body) { fontStyle = FontStyle.Bold, fontSize = scaled(1.15f), alignment = TextAnchor.MiddleCenter };
            adBody = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontSize = scaled(0.95f) };
            paperTitle = new GUIStyle(body) { fontStyle = FontStyle.Bold, fontSize = scaled(2.4f), alignment = TextAnchor.MiddleCenter };
            dateLine = new GUIStyle(caption) { alignment = TextAnchor.MiddleCenter };
            month = new GUIStyle(body) { wordWrap = false };
        }
    }
}
