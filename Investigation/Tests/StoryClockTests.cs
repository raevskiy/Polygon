using System.Collections.Generic;
using Ink.Runtime;
using NUnit.Framework;

namespace KopliSoft.Investigation.Tests
{
    public class StoryClockTests
    {
        private StoryClock clock;
        private List<string> events;

        [SetUp]
        public void SetUp()
        {
            clock = new StoryClock(7, 21);
            events = new List<string>();
            clock.DayStarted += () => events.Add("day " + clock.Day + " " + clock.Hour + ":" + clock.Minute.ToString("00"));
            clock.NightStarted += () => events.Add("night " + clock.Day + " " + clock.Hour + ":" + clock.Minute.ToString("00"));
        }

        [Test]
        public void SetGivesDateAndTimeWithoutEvents()
        {
            clock.Set(4, 18.5);
            Assert.AreEqual(4, clock.Day);
            Assert.AreEqual(18, clock.Hour);
            Assert.AreEqual(30, clock.Minute);
            Assert.IsTrue(clock.IsDaytime);
            Assert.IsEmpty(events);

            clock.Set(5, 3);
            Assert.IsFalse(clock.IsDaytime);
        }

        [Test]
        public void FlowingThroughTheEveningAndTheMorning()
        {
            clock.Set(4, 20.5);
            clock.Advance(20);
            Assert.IsEmpty(events);
            clock.Advance(20);
            CollectionAssert.AreEqual(new[] { "night 4 21:00" }, events);

            clock.Advance(10 * 60 + 10);
            CollectionAssert.AreEqual(new[] { "night 4 21:00", "day 5 7:00" }, events);
        }

        [Test]
        public void TheDateChangesAtMidnight()
        {
            clock.Set(4, 23.5);
            clock.Advance(60);
            Assert.AreEqual(5, clock.Day);
            Assert.IsEmpty(events);
        }

        // Sleeping before the evening must still pass the night: the bug of polling the sky's time.
        [Test]
        public void SleepingBeforeTheEveningPassesTheNightAndTheMorning()
        {
            clock.Set(4, 19);
            clock.AdvanceTo(7.98);
            CollectionAssert.AreEqual(new[] { "night 4 21:00", "day 5 7:00" }, events);
            Assert.AreEqual(5, clock.Day);
            Assert.AreEqual(7, clock.Hour);
            Assert.AreEqual(58, clock.Minute);
        }

        [Test]
        public void SleepingInTheDaytimeSleepsUntilTheNextMorning()
        {
            clock.Set(5, 10);
            clock.AdvanceTo(8);
            CollectionAssert.AreEqual(new[] { "night 5 21:00", "day 6 7:00" }, events);
        }

        [Test]
        public void SleepingAfterMidnightWakesTheSameDate()
        {
            clock.Set(5, 2);
            clock.AdvanceTo(8);
            CollectionAssert.AreEqual(new[] { "day 5 7:00" }, events);
        }

        [Test]
        public void ALongJumpRaisesEveryMorningInOrder()
        {
            clock.Set(4, 18);
            clock.Advance(2 * StoryClock.MinutesPerDay);
            CollectionAssert.AreEqual(new[] { "night 4 21:00", "day 5 7:00", "night 5 21:00", "day 6 7:00" }, events);
            Assert.AreEqual(6, clock.Day);
            Assert.AreEqual(18, clock.Hour);
        }

        [Test]
        public void StartingExactlyAtTheMorningDoesNotRaiseItAgain()
        {
            clock.Set(5, 7);
            clock.Advance(1);
            Assert.IsEmpty(events);
        }

        [Test]
        public void TimeOnlyMovesForward()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => clock.Advance(-1));
        }

        private const string Ink = @"
EXTERNAL day()
EXTERNAL hour()
EXTERNAL now()
EXTERNAL spend_time(minutes)
=== function day()
~ return 0
=== function hour()
~ return 0
=== function now()
~ return 0
=== function spend_time(minutes)
~ return
VAR ready_at = 0

=== order ===
~ ready_at = now() + 24 * 60
Clerk: Day {day()}, {hour()} o'clock. Come back tomorrow.
-> DONE

=== wait ===
~ spend_time(90)
-> DONE

=== collect ===
{ now() >= ready_at:
    Clerk: Ready.
- else:
    Clerk: Not yet.
}
-> DONE
";

        [Test]
        public void InkReadsTheClockAndSpendsTime()
        {
            var story = new Story(new Ink.Compiler(Ink).Compile().ToJson());
            clock.Set(4, 10);
            InkClockBindings.Bind(story, () => clock, null);

            story.ChoosePathString("order");
            Assert.AreEqual("Clerk: Day 4, 10 o'clock. Come back tomorrow.", story.ContinueMaximally().Trim());

            story.ChoosePathString("wait");
            story.ContinueMaximally();
            Assert.AreEqual(11, clock.Hour);
            Assert.AreEqual(30, clock.Minute);

            story.ChoosePathString("collect");
            Assert.AreEqual("Clerk: Not yet.", story.ContinueMaximally().Trim());

            clock.AdvanceTo(10);
            story.ChoosePathString("collect");
            Assert.AreEqual("Clerk: Ready.", story.ContinueMaximally().Trim());
        }
    }
}
