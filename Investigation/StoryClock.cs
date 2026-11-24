using System;

namespace KopliSoft.Investigation
{
    /// <summary>
    /// The game's time: the day of the month and the minutes since midnight. The single source of time for the sky,
    /// day and night, and the story. Pure C#, so it can be tested without Unity.
    /// Time only moves forward, through <see cref="Advance"/> (time flowing, spending time) and <see cref="AdvanceTo"/>
    /// (sleeping until a time). Every morning and evening it passes is raised, in order, even in one big jump.
    /// </summary>
    public class StoryClock
    {
        public const double MinutesPerDay = 24 * 60;

        private readonly double morningMinute;
        private readonly double eveningMinute;
        private double minutes; // since midnight of the month's day 0, so that Day is the day of the month

        /// <param name="morningHour">When the day starts (DayStarted), e.g. 7.</param>
        /// <param name="eveningHour">When the night starts (NightStarted), e.g. 21.</param>
        public StoryClock(double morningHour, double eveningHour)
        {
            if (morningHour < 0 || eveningHour > 24 || morningHour >= eveningHour)
            {
                throw new ArgumentException("Need 0 <= morning < evening <= 24");
            }
            morningMinute = morningHour * 60;
            eveningMinute = eveningHour * 60;
        }

        /// <summary>Raised when the clock passes the morning hour. Day is already the new date.</summary>
        public event Action DayStarted;
        /// <summary>Raised when the clock passes the evening hour.</summary>
        public event Action NightStarted;
        /// <summary>Raised after any change of the time (each Advance, and Set).</summary>
        public event Action Changed;

        /// <summary>Minutes since midnight of day 0. Grows forever; compare and add to it for deadlines.</summary>
        public double TotalMinutes
        {
            get { return minutes; }
        }

        /// <summary>The day of the month. The date changes at midnight.</summary>
        public int Day
        {
            get { return (int)Math.Floor(minutes / MinutesPerDay); }
        }

        /// <summary>The time of day in hours, 0 to 24 (e.g. 18.5 is 18:30).</summary>
        public double TimeOfDay
        {
            get { return MinuteOfDay(minutes) / 60; }
        }

        public int Hour
        {
            get { return (int)Math.Floor(MinuteOfDay(minutes) / 60); }
        }

        public int Minute
        {
            get { return (int)Math.Floor(MinuteOfDay(minutes) % 60); }
        }

        /// <summary>Between the morning and the evening hour.</summary>
        public bool IsDaytime
        {
            get { return IsDaytimeAt(minutes); }
        }

        /// <summary>Sets the date and time without raising mornings or evenings (a new game, loading).</summary>
        public void Set(int day, double timeOfDay)
        {
            if (timeOfDay < 0 || timeOfDay >= 24)
            {
                throw new ArgumentOutOfRangeException("timeOfDay", "Must be in [0, 24)");
            }
            minutes = day * MinutesPerDay + timeOfDay * 60;
            RaiseChanged();
        }

        /// <summary>Moves the time forward, raising every morning and evening passed on the way.</summary>
        public void Advance(double byMinutes)
        {
            if (byMinutes < 0)
            {
                throw new ArgumentOutOfRangeException("byMinutes", "Time only moves forward");
            }
            if (byMinutes == 0)
            {
                return;
            }
            var end = minutes + byMinutes;
            // Step from boundary to boundary, so the listeners see the right time at each one.
            while (true)
            {
                var next = NextBoundaryAfter(minutes);
                if (next > end)
                {
                    break;
                }
                minutes = next;
                if (MinuteOfDay(next) == morningMinute)
                {
                    Raise(DayStarted);
                }
                else
                {
                    Raise(NightStarted);
                }
            }
            minutes = end;
            RaiseChanged();
        }

        /// <summary>
        /// Moves forward to the next time the clock shows the given time of day, e.g. AdvanceTo(8) to sleep until 8:00.
        /// If it is that time exactly now, a whole day passes.
        /// </summary>
        public void AdvanceTo(double timeOfDay)
        {
            if (timeOfDay < 0 || timeOfDay >= 24)
            {
                throw new ArgumentOutOfRangeException("timeOfDay", "Must be in [0, 24)");
            }
            var delta = timeOfDay * 60 - MinuteOfDay(minutes);
            if (delta <= 0)
            {
                delta += MinutesPerDay;
            }
            Advance(delta);
        }

        private double NextBoundaryAfter(double at)
        {
            var dayStart = Math.Floor(at / MinutesPerDay) * MinutesPerDay;
            var minuteOfDay = at - dayStart;
            if (minuteOfDay < morningMinute)
            {
                return dayStart + morningMinute;
            }
            if (minuteOfDay < eveningMinute)
            {
                return dayStart + eveningMinute;
            }
            return dayStart + MinutesPerDay + morningMinute;
        }

        private bool IsDaytimeAt(double at)
        {
            var minuteOfDay = MinuteOfDay(at);
            return minuteOfDay >= morningMinute && minuteOfDay < eveningMinute;
        }

        private static double MinuteOfDay(double at)
        {
            var result = at % MinutesPerDay;
            return result < 0 ? result + MinutesPerDay : result;
        }

        private static void Raise(Action action)
        {
            if (action != null)
            {
                action();
            }
        }

        private void RaiseChanged()
        {
            Raise(Changed);
        }
    }
}
