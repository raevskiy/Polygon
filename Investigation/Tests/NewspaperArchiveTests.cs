using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace KopliSoft.Investigation.Tests
{
    public class NewspaperArchiveTests
    {
        private const string Json = @"{
  ""papers"": [
    { ""id"": ""daily"", ""title"": ""The Daily"" },
    { ""id"": ""weekly"", ""title"": ""The Weekly"" }
  ],
  ""issues"": [
    { ""paper"": ""weekly"", ""date"": ""1900-01-02"", ""articles"": [ { ""id"": ""w1"", ""headline"": ""Fair opens"" } ] },
    { ""paper"": ""daily"", ""date"": ""1900-01-02"", ""articles"": [
      { ""id"": ""d1"", ""headline"": ""Bridge finished"", ""text"": ""The new bridge is open."", ""note"": ""bridge"" }
    ] }
  ]
}";

        private static CaseDefinition Case(params string[] words)
        {
            var definition = new CaseDefinition { id = "test" };
            definition.notes.Add(new NoteDefinition
            {
                id = "bridge", title = "Bridge finished", text = "The new bridge is open.", kind = "document", source = "The Daily, 2 January 1900"
            });
            definition.forbiddenWords.AddRange(words);
            return definition;
        }

        [Test]
        public void FindsIssuesByDateInPaperOrder()
        {
            var archive = NewspaperArchive.FromJson(Json);
            var day = new DateTime(1900, 1, 2);

            CollectionAssert.AreEqual(new[] { "daily", "weekly" }, archive.IssuesOn(day).Select(i => i.paper));
            Assert.AreEqual("w1", archive.FindIssue("weekly", day).articles.Single().id);
            Assert.IsNull(archive.FindIssue("weekly", day.AddDays(1)));
            CollectionAssert.AreEqual(new[] { "bridge" }, archive.NoteIds);
        }

        [Test]
        public void ListsTheDaysWithIssuesOldestFirst()
        {
            var archive = NewspaperArchive.FromJson(Json);
            archive.issues.Add(new IssueDefinition { paper = "daily", date = "1899-12-31" });
            archive.issues.Add(new IssueDefinition { paper = "daily", date = "not a date" });

            CollectionAssert.AreEqual(new[] { new DateTime(1899, 12, 31), new DateTime(1900, 1, 2) }, archive.Dates);
        }

        [Test]
        public void NotesFromTheArchiveCountAsObtainableForTheCase()
        {
            var archive = NewspaperArchive.FromJson(Json);
            Func<IEnumerable<string>, bool> warnsAboutBridge = sources => CaseValidator.Validate(Case(), null, null, sources)
                .Any(i => i.Location == "note bridge" && i.Message.Contains("cannot be obtained"));

            Assert.IsTrue(warnsAboutBridge(null));
            Assert.IsFalse(warnsAboutBridge(archive.NoteIds));
        }

        [Test]
        public void EveryArticleWithTextCanBeWrittenDown()
        {
            var archive = NewspaperArchive.FromJson(Json);
            archive.issues[0].articles.Add(new ArticleDefinition { id = "w2", headline = "Rain", text = "It rained.\n\nThen it stopped." });
            archive.issues[0].articles.Add(new ArticleDefinition { id = "w3", kind = ArticleKind.Ad, text = "Buy soap." });

            Assert.AreEqual("bridge", NewspaperArchive.NoteIdOf(archive.issues[1].articles[0]));
            Assert.IsNull(NewspaperArchive.NoteIdOf(archive.issues[0].articles[0]), "a headline alone gives nothing");

            var clippings = archive.ClippingNotes().ToList();
            CollectionAssert.AreEqual(new[] { "w2", "w3" }, clippings.Select(n => n.id));
            Assert.AreEqual("Rain", clippings[0].title);
            Assert.AreEqual("It rained.", clippings[0].text);
            Assert.AreEqual("The Weekly, 2 January 1900", clippings[0].source);
            Assert.AreEqual("Advertisement", clippings[1].title);
        }

        [Test]
        public void ClippingsJoinTheCaseAndSurviveLoading()
        {
            var archive = NewspaperArchive.FromJson(Json);
            archive.issues[0].articles.Add(new ArticleDefinition { id = "w2", headline = "Rain", text = "It rained." });
            var definition = Case();
            definition.AddNotes(archive.ClippingNotes());
            definition.AddNotes(archive.ClippingNotes());

            Assert.AreEqual(1, definition.notes.Count(n => n.id == "w2"));
            var caseFile = new CaseFile(definition);
            Assert.IsTrue(caseFile.AddNote("w2"));
            Assert.IsTrue(caseFile.AddNote("bridge"));
            var loaded = new CaseFile(definition);
            loaded.RestoreState(caseFile.CaptureState());
            Assert.IsTrue(loaded.HasNote("w2"));
            Assert.AreEqual(CombineOutcome.NoMatch, loaded.Combine(new[] { "w2", "bridge" }, Relation.Match).Outcome);
        }

        [Test]
        public void ACluesNoteMustReadLikeAnyClipping()
        {
            var archive = NewspaperArchive.FromJson(Json);
            var definition = Case();
            definition.FindNote("bridge").title = "Bridge";

            var warnings = NewspaperArchiveValidator.Validate(archive, definition).Select(i => i.ToString()).ToList();

            Assert.That(warnings, Has.Some.Contains("should read like the clipping of any other article"));
        }

        [Test]
        public void ArticleIdsMustNotClashWithCaseNotes()
        {
            var archive = NewspaperArchive.FromJson(Json);
            archive.issues[0].articles.Add(new ArticleDefinition { id = "bridge", headline = "Bridge again", text = "Still open." });

            var errors = NewspaperArchiveValidator.Validate(archive, Case()).Select(i => i.ToString()).ToList();

            Assert.That(errors, Has.Some.Contains("also a note id in the case file"));
        }

        [Test]
        public void QuotedNotesFollowTheirSourcesWordRules()
        {
            var definition = Case("bridge");
            Func<IEnumerable<string>, bool> warnsAboutWords = sources => CaseValidator.Validate(definition, null, null, sources)
                .Any(i => i.Location == "note bridge" && i.Message.Contains("bridge"));

            Assert.IsTrue(warnsAboutWords(null));
            Assert.IsFalse(warnsAboutWords(new[] { "bridge" }));
        }

        [Test]
        public void ValidArchiveHasNoIssues()
        {
            CollectionAssert.IsEmpty(NewspaperArchiveValidator.Validate(NewspaperArchive.FromJson(Json), Case()));
        }

        [Test]
        public void ValidatorCatchesBrokenData()
        {
            var archive = NewspaperArchive.FromJson(Json);
            archive.issues.Add(new IssueDefinition { paper = "monthly", date = "1900-13-01" });
            archive.issues[1].articles.Add(new ArticleDefinition { id = "w1", headline = "Fair", note = "missing" });

            var errors = NewspaperArchiveValidator.Validate(archive, Case()).Select(i => i.ToString()).ToList();

            Assert.That(errors, Has.Some.Contains("unknown paper 'monthly'"));
            Assert.That(errors, Has.Some.Contains("date must be yyyy-MM-dd"));
            Assert.That(errors, Has.Some.Contains("has no articles"));
            Assert.That(errors, Has.Some.Contains("article w1: is defined 2 times"));
            Assert.That(errors, Has.Some.Contains("unknown note 'missing'"));
            Assert.That(errors, Has.Some.Contains("gives a note but has no text"));
        }

        [Test]
        public void SplitsTextIntoParagraphs()
        {
            CollectionAssert.AreEqual(new[] { "One.", "Two,\nstill two." }, ArticleText.Paragraphs("One.\r\n\r\n  Two,\nstill two.\n\n\n\n"));
            CollectionAssert.IsEmpty(ArticleText.Paragraphs(null));
        }

        [Test]
        public void AdsNeedTextAndKindsMustBeKnown()
        {
            var archive = NewspaperArchive.FromJson(Json);
            archive.issues[0].articles.Add(new ArticleDefinition { id = "ad1", kind = ArticleKind.Ad });
            archive.issues[0].articles.Add(new ArticleDefinition { id = "ad2", kind = ArticleKind.Ad, text = "Shoes repaired." });
            archive.issues[0].articles.Add(new ArticleDefinition { id = "x1", kind = "poem", headline = "Spring" });

            var errors = NewspaperArchiveValidator.Validate(archive, Case()).Select(i => i.ToString()).ToList();

            Assert.That(errors, Has.Some.Contains("article ad1: has no text"));
            Assert.That(errors, Has.None.Contains("article ad2"));
            Assert.That(errors, Has.Some.Contains("unknown kind 'poem'"));
        }

        [Test]
        public void ValidatorWarnsAboutTheCasesForbiddenWords()
        {
            var warnings = NewspaperArchiveValidator.Validate(NewspaperArchive.FromJson(Json), Case("bridge"))
                .Where(i => i.Severity == IssueSeverity.Warning).Select(i => i.ToString()).ToList();
            Assert.That(warnings, Has.Some.Contains("article d1"));
        }

        [Test]
        public void TheArchivesOwnForbiddenWordsReplaceTheCases()
        {
            var archive = NewspaperArchive.FromJson(Json);
            archive.forbiddenWords = new List<string> { "fair" };

            var warnings = NewspaperArchiveValidator.Validate(archive, Case("bridge"))
                .Where(i => i.Severity == IssueSeverity.Warning).Select(i => i.ToString()).ToList();

            Assert.That(warnings, Has.None.Contains("article d1"));
            Assert.That(warnings, Has.Some.Contains("article w1"));
        }
    }
}
