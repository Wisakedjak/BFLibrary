using System;
using System.Collections;
using UnityEngine;

namespace BFL
{
    public static class PooledTimerExtensions
    {
        /// <summary>Run once after an unscaled delay while this exact pooled lifetime is valid.</summary>
        public static Coroutine DelayAction<T>(this PooledInstance<T> lease, MonoBehaviour runner,
            Action<T> action, float seconds) where T : class
            => lease.StartTimer(runner, seconds, action, TimerClock.RealTime).Routine;

        /// <summary>Starts a controllable timer scoped to this particular checkout of the object.</summary>
        public static GameTimer StartTimer<T>(this PooledInstance<T> lease, MonoBehaviour runner,
            float seconds, Action<T> action, TimerClock clock = TimerClock.GameTime) where T : class
        {
            if (lease == null) throw new ArgumentException("An active pooled lifetime is required.", nameof(lease));
            if (action == null) throw new ArgumentNullException(nameof(action));
            return new GameTimer(runner, seconds, () => action(lease.Instance), clock, () => lease.IsValid);
        }
    }

    public class Coroutines
    {
        /// <summary> 
        /// Delays action by specified number of seconds.
        /// <param name="monoBehaviour"><see cref="MonoBehaviour"/> to piggyback the <see cref="Coroutine"/> from.</param>
        /// <param name="delayedAction">Action to call after delay.</param>
        /// <param name="timeInSec">How many realtime seconds will be waiting.</param>
        /// </summary>
        public static Coroutine DelayAction(MonoBehaviour monoBehaviour, Action delayedAction, float timeInSec)
        {
            IEnumerator DelayActionRoutine()
            {
                yield return new WaitForSecondsRealtime(timeInSec);
            
                delayedAction.Invoke();
            }

            return monoBehaviour.StartCoroutine(DelayActionRoutine());
        }
    }
}
