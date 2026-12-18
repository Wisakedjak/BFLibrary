using System;
using System.Collections;
using UnityEngine;

namespace BFL
{
    public enum TimerClock { GameTime, RealTime }

    /// <summary>A one-shot countdown driven by an active coroutine host on Unity's main thread.</summary>
    public sealed class GameTimer
    {
        private readonly TimerClock clock;
        private readonly MonoBehaviour runner;
        private readonly Func<bool> valid;
        private double deadline, pausedRemaining;
        private bool ended;
        public bool IsPaused { get; private set; }
        public bool IsDone => ended || !runner || !runner.gameObject.activeInHierarchy || (valid != null && !valid());
        private double Now => clock == TimerClock.GameTime ? Time.timeAsDouble : Time.realtimeSinceStartupAsDouble;
        public float Remaining => IsDone ? 0f : (float)(IsPaused ? pausedRemaining : Math.Max(0, deadline - Now));
        internal Coroutine Routine { get; private set; }

        /// <summary>Starts a countdown that uses scaled game time by default.</summary>
        public static GameTimer Start(MonoBehaviour runner, float seconds, Action callback, TimerClock clock = TimerClock.GameTime)
            => new GameTimer(runner, seconds, callback, clock, null);

        /// <summary>Starts the countdown and binds its validity to the optional lifetime check.</summary>
        internal GameTimer(MonoBehaviour runner, float seconds, Action callback, TimerClock clock, Func<bool> valid)
        {
            if (!runner || !runner.gameObject.activeInHierarchy) throw new ArgumentException("An active GameObject is required.", nameof(runner));
            if (callback == null) throw new ArgumentNullException(nameof(callback));
            if (float.IsInfinity(seconds) || float.IsNaN(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            this.clock = clock;
            this.runner = runner;
            this.valid = valid;
            deadline = Now + seconds;
            Routine = runner.StartCoroutine(CountDown(callback));
        }

        /// <summary>Freezes the remaining duration until Resume is called.</summary>
        public void Pause()
        {
            if (IsPaused || IsDone) return;
            pausedRemaining = Remaining;
            IsPaused = true;
        }

        /// <summary>Continues the countdown from its paused duration.</summary>
        public void Resume()
        {
            if (!IsPaused || IsDone) return;
            deadline = Now + pausedRemaining;
            IsPaused = false;
        }

        /// <summary>Ends the countdown without invoking its callback.</summary>
        public void Cancel()
        {
            ended = true;
            IsPaused = false;
            if (runner && Routine != null) runner.StopCoroutine(Routine);
            Routine = null;
        }

        /// <summary>Checks the lifetime each frame and dispatches a due callback once.</summary>
        private IEnumerator CountDown(Action callback)
        {
            try
            {
                do
                {
                    yield return null;
                    if (IsDone) yield break;
                } while (IsPaused || Now < deadline);
                ended = true;
                callback();
            }
            finally { ended = true; IsPaused = false; Routine = null; }
        }
    }
}
