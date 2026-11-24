using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace KopliSoft.Investigation.Tests
{
    /// <summary>
    /// Checks the real story content in Assets/Story. Fails on any validation error, warnings are only printed.
    /// </summary>
    public class StoryDataTests
    {
        private static string[] Chapters()
        {
            return StoryFiles.ChapterFolders().ToArray();
        }

        [TestCaseSource(nameof(Chapters))]
        public void CaseDataIsValid(string chapterFolder)
        {
            var definition = StoryFiles.LoadCase(chapterFolder);
            var archives = StoryFiles.LoadArchives(chapterFolder);
            var issues = CaseValidator.Validate(definition, StoryFiles.InkFiles(chapterFolder), null, archives.SelectMany(a => a.NoteIds));
            issues.AddRange(archives.SelectMany(a => NewspaperArchiveValidator.Validate(a, definition)));
            foreach (var warning in issues.Where(i => i.Severity == IssueSeverity.Warning))
            {
                TestContext.WriteLine(warning);
            }
            var errors = issues.Where(i => i.Severity == IssueSeverity.Error).Select(i => i.ToString()).ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [TestCaseSource(nameof(Chapters))]
        public void InkCompilesAndBindsToCase(string chapterFolder)
        {
            var definition = StoryFiles.LoadCase(chapterFolder);
            var story = StoryFiles.CompileChapter(chapterFolder);
            InkCaseBindings.Bind(story, new CaseFile(definition), message => Assert.Fail(message));
            Assert.DoesNotThrow(() => story.ContinueMaximally());
        }

        private static IEnumerable<TestCaseData> Knots()
        {
            var knot = new Regex(@"^\s*===\s*(?!function\b)([A-Za-z0-9_]+)", RegexOptions.Multiline);
            foreach (var chapter in Chapters())
            {
                foreach (var file in StoryFiles.InkFiles(chapter))
                {
                    foreach (Match match in knot.Matches(file.Source))
                    {
                        yield return new TestCaseData(chapter, match.Groups[1].Value).SetName("KnotPlaysToTheEnd(" + match.Groups[1].Value + ")");
                    }
                }
            }
        }

        /// <summary>
        /// Plays every conversation and expects it to finish without ink errors. It takes the first choice it has not
        /// taken yet; when every offered choice was taken, the last one (usually "back" or "goodbye"), so menus that loop
        /// back to themselves are explored instead of repeated forever.
        /// </summary>
        [TestCaseSource(nameof(Knots))]
        public void KnotPlaysToTheEnd(string chapterFolder, string knot)
        {
            var definition = StoryFiles.LoadCase(chapterFolder);
            var story = StoryFiles.CompileChapter(chapterFolder);
            var errors = new List<string>();
            story.onError += (message, type) => errors.Add(type + ": " + message);
            InkCaseBindings.Bind(story, new CaseFile(definition), message => errors.Add(message));
            var session = new DialogueSession(story, definition);
            session.Begin(knot);

            var lines = 0;
            var taken = new HashSet<string>();
            for (var step = session.Next(); step.Kind != DialogueStepKind.End; step = session.Next())
            {
                Assert.Less(++lines, 1000, "The conversation does not end when exploring its choices");
                if (step.Kind == DialogueStepKind.Choices)
                {
                    var choices = step.Choices.ToList();
                    var index = choices.FindIndex(c => !taken.Contains(c));
                    if (index < 0)
                    {
                        index = choices.Count - 1;
                    }
                    taken.Add(choices[index]);
                    session.Choose(index);
                }
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
            // A knot may be silent in the starting state, e.g. a trigger that waits for later in the story; its own tests cover that.
            if (lines == 0)
            {
                Assert.Pass("Silent in the starting state");
            }
        }

        [Test]
        public void ValidatorCatchesBrokenReferences()
        {
            var definition = CaseDefinition.FromJson(@"{
                ""id"": ""broken"",
                ""notes"": [ { ""id"": ""a"", ""title"": ""A"", ""text"": ""a"" }, { ""id"": ""a"", ""title"": ""A2"", ""text"": ""a"" } ],
                ""conclusions"": [ { ""id"": ""x"", ""title"": ""X"", ""text"": ""x"", ""requires"": [""a"", ""missing""], ""startsTasks"": [""no_task""] } ],
                ""tasks"": []
            }");
            var ink = new[] { new InkSourceFile("t.ink", "Hello. #note:ghost\n{ has_conclusion(\"nothing\") }") };

            var errors = CaseValidator.Validate(definition, ink).Where(i => i.Severity == IssueSeverity.Error).Select(i => i.ToString()).ToList();

            Assert.That(errors, Has.Some.Contains("card a: is defined 2 times"));
            Assert.That(errors, Has.Some.Contains("unknown card 'missing'"));
            Assert.That(errors, Has.Some.Contains("unknown task 'no_task'"));
            Assert.That(errors, Has.Some.Contains("unknown note 'ghost'"));
            Assert.That(errors, Has.Some.Contains("unknown conclusion 'nothing'"));
            Assert.That(errors, Has.Some.Contains("conclusion x: can never be reached"));
        }

        [Test]
        public void ValidatorWarnsWhenTheTruthDependsOnAWrongConclusion()
        {
            var definition = CaseDefinition.FromJson(@"{
                ""id"": ""t"",
                ""notes"": [ { ""id"": ""a"", ""title"": ""A"", ""text"": ""a"", ""legacyItemId"": 1 },
                             { ""id"": ""b"", ""title"": ""B"", ""text"": ""b"", ""legacyItemId"": 2 },
                             { ""id"": ""c"", ""title"": ""C"", ""text"": ""c"", ""legacyItemId"": 3 } ],
                ""conclusions"": [
                    { ""id"": ""trap"", ""title"": ""Trap"", ""text"": ""trap"", ""requires"": [""a"", ""b""], ""wrong"": true },
                    { ""id"": ""built_on_trap"", ""title"": ""X"", ""text"": ""x"", ""requires"": [""trap"", ""c""] },
                    { ""id"": ""fine"", ""title"": ""Y"", ""text"": ""y"", ""requires"": [""a"", ""c""] },
                    { ""id"": ""deeper_trap"", ""title"": ""Z"", ""text"": ""z"", ""requires"": [""trap"", ""c""], ""relation"": ""contradiction"", ""wrong"": true }
                ]
            }");

            var warnings = CaseValidator.Validate(definition, null).Where(i => i.Severity == IssueSeverity.Warning).Select(i => i.ToString()).ToList();

            Assert.That(warnings, Has.Some.Contains("conclusion built_on_trap: is correct but can only be reached through wrong conclusions"));
            Assert.That(warnings, Has.None.Contains("conclusion fine:"));
            // Wrong conclusions may build on each other.
            Assert.That(warnings, Has.None.Contains("conclusion deeper_trap:"));
        }

        [Test]
        public void ValidatorWarnsAboutTheCasesForbiddenWords()
        {
            var definition = CaseDefinition.FromJson(@"{ ""id"": ""t"", ""forbiddenWords"": [ ""dragon"" ],
                ""notes"": [ { ""id"": ""a"", ""title"": ""A"", ""text"": ""A Dragon was seen."", ""legacyItemId"": 1 } ] }");
            var ink = new[] { new InkSourceFile("t.ink", "Guide: No dragons here.") };

            var warnings = CaseValidator.Validate(definition, ink).Where(i => i.Severity == IssueSeverity.Warning).Select(i => i.ToString()).ToList();

            Assert.That(warnings, Has.Some.Contains("note a: contains the forbidden word 'dragon'"));
            Assert.That(warnings, Has.Some.Contains("t.ink:1: contains the forbidden word 'dragon'"));
        }

        [Test]
        public void ForbiddenWordPatternsMatchWholeWordsOnly()
        {
            var definition = CaseDefinition.FromJson(@"{ ""id"": ""t"", ""forbiddenWords"": [ ""/\\bXYZ\\b/"" ],
                ""notes"": [ { ""id"": ""a"", ""title"": ""A"", ""text"": ""The XYZ is closed."", ""legacyItemId"": 1 },
                             { ""id"": ""b"", ""title"": ""B"", ""text"": ""XYZed and xyz are fine."", ""legacyItemId"": 2 } ] }");

            var warnings = CaseValidator.Validate(definition, null).Where(i => i.Severity == IssueSeverity.Warning).Select(i => i.ToString()).ToList();

            Assert.That(warnings, Has.Some.Contains("note a: contains the forbidden word"));
            Assert.That(warnings, Has.None.Contains("note b:"));
        }

        [Test]
        public void ValidatorWarnsAboutOldRegistrations()
        {
            var definition = CaseDefinition.FromJson(@"{ ""id"": ""t"", ""notes"": [ { ""id"": ""a"", ""title"": ""A"", ""text"": ""AB485 landed."", ""legacyItemId"": 1 } ] }");
            var ink = new[] { new InkSourceFile("t.ink", "XY1234 left, CIV-111-1234 too.") };

            var warnings = CaseValidator.Validate(definition, ink).Where(i => i.Severity == IssueSeverity.Warning).Select(i => i.ToString()).ToList();

            Assert.That(warnings, Has.Some.Contains("'AB485' looks like an old-style aircraft registration"));
            Assert.That(warnings, Has.Some.Contains("'XY1234' looks like an old-style aircraft registration"));
            Assert.That(warnings, Has.None.Contains("CIV-111-1234"));
        }
    }
}
