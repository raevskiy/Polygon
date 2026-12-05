using NUnit.Framework;

namespace KopliSoft.Investigation.Tests
{
    public class StageDirectionsTests
    {
        [Test]
        public void StageDirectionsBecomeMarkedUpParentheses()
        {
            Assert.AreEqual("{i}(smiles){/i} Hello.", StageDirections.Format("<smiles> Hello.", "{i}", "{/i}"));
            Assert.AreEqual("{i}(The guide waves){/i}", StageDirections.Format("< The guide waves >", "{i}", "{/i}"));
            Assert.AreEqual("A {i}(pause){/i} and {i}(a nod){/i}.", StageDirections.Format("A <pause> and <a nod>.", "{i}", "{/i}"));
        }

        [Test]
        public void RichTextTagsStayAsTheyAre()
        {
            const string text = "<b>Bold</b>, <color=#ff0000>red</color>, <size=20>big</size>";
            Assert.AreEqual(text, StageDirections.Format(text, "{i}", "{/i}"));
            Assert.AreEqual("", StageDirections.Format("", "{i}", "{/i}"));
            Assert.IsNull(StageDirections.Format(null, "{i}", "{/i}"));
        }
    }
}
