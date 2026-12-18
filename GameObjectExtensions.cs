using System;
using System.Collections;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BFL
{
    public static class GameObjectExtensions
    {
        /// <summary> 
        /// More elegant way of writing Destroy(gameObject).
        /// </summary>
        public static void Destroy(this GameObject go)
        {
            Object.Destroy(go);
        }
        
        /// <summary> 
        /// More elegant way of writing DestroyImmediate(gameObject).
        /// For use in the Editor only!
        /// </summary>
        public static void DestroyImmediate(this GameObject go)
        {
            Object.DestroyImmediate(go);
        }

        /// <summary>
        /// Checks if the animator is currently playing an animation.
        /// See this <a href="https://answers.unity.com/questions/362629/how-can-i-check-if-an-animation-is-being-played-or.html">Unity Forum</a> post for more information.
        /// </summary>
        /// <param name="animator">Animator to be checked.</param>
        /// <returns>True if it's playing; false otherwise.</returns>
        public static bool IsAnimatorPlaying(this Animator animator)
        {
            if (!animator || !animator.isActiveAndEnabled || !animator.runtimeAnimatorController || animator.speed == 0f) return false;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            float speed = animator.speed * state.speed * state.speedMultiplier;
            return speed != 0f && (state.loop || (speed > 0f ? state.normalizedTime < 1f : state.normalizedTime > 0f));
        }

        /// <summary>
        /// Writes the object to the Debug Console.
        /// </summary>
        /// <param name="msg">Object to be logged.</param>
        /// <param name="type">Type of log.</param>
        /// <returns></returns>
        public static void Print(this object msg, LogType type = LogType.Log)
        {
            switch (type)
            {
                case LogType.Log:
                    Debug.Log(msg);
                    break;
                case LogType.Warning:
                    Debug.LogWarning(msg);
                    break;
                case LogType.Exception:
                case LogType.Error:
                    Debug.LogError(msg);
                    break;
                case LogType.Assert:
                    Debug.LogAssertion(msg);
                    break;
            }
        }
    }
}
