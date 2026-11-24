using System;
using Ink.Runtime;

namespace KopliSoft.Investigation
{
    /// <summary>
    /// Implements the time functions declared in case_functions.ink: day(), hour(), minute(), now() and spend_time(minutes).
    /// now() is the total minutes of the clock, for deadlines: ~ ready_at = now() + 24 * 60, later { now() >= ready_at: ... }.
    /// </summary>
    public static class InkClockBindings
    {
        /// <param name="clock">Looked up at every call, so the clock may be created after the story.</param>
        /// <param name="spendTime">How spend_time moves the clock. The game delays it until the story is between lines,
        /// because a morning passed on the way runs ink functions of its own. Null: the clock moves at once.</param>
        public static void Bind(Story story, Func<StoryClock> clock, Action<int> spendTime)
        {
            story.allowExternalFunctionFallbacks = true;
            if (spendTime == null)
            {
                spendTime = minutes => clock().Advance(minutes);
            }

            story.BindExternalFunction("day", () => (object)clock().Day, true);
            story.BindExternalFunction("hour", () => (object)clock().Hour, true);
            story.BindExternalFunction("minute", () => (object)clock().Minute, true);
            story.BindExternalFunction("now", () => (object)(int)Math.Floor(clock().TotalMinutes), true);
            story.BindExternalFunction("spend_time", (int minutes) =>
            {
                if (minutes > 0)
                {
                    spendTime(minutes);
                }
            }, false);
        }
    }
}
