using UnityEngine;

namespace BFL
{
    public static class MovementExtensions
    {
        /// <summary> 
        /// Smoothly makes the Rigidbody2D follow the current mouse position.
        /// Should be used in FixedUpdate (recommended).
        /// <param name="speed">Follow speed.</param>
        /// <param name="rotateSpeed">Turning speed.</param>
        /// </summary>
        public static void FollowMouse2D(this Rigidbody2D rb, float speed = 5f, float rotateSpeed = 200f)
        {
            // Homing behaviour from: https://github.com/Brackeys/Homing-Missile/blob/master/Homing%20Missile/Assets/HomingMissile.cs
            
            FollowMouse2D(rb, Camera.main, speed, rotateSpeed);
        }

        /// <summary>Steers the body toward the mouse using the supplied camera.</summary>
        public static void FollowMouse2D(this Rigidbody2D rb, Camera camera, float speed = 5f, float rotateSpeed = 200f)
        {
            if (!camera) return;
            rb.FollowPoint2D(camera.ScreenToWorldPoint(Input.mousePosition), speed, rotateSpeed);
        }

        /// <summary>Steers the body toward the target's world position.</summary>
        public static void FollowObject2D(this Rigidbody2D rb, GameObject go, float speed = 5f, float rotateSpeed = 200f)
            => rb.FollowPoint2D(go.transform.position, speed, rotateSpeed);

        /// <summary>Steers the body toward the target's world position.</summary>
        public static void FollowObject2D(this Rigidbody2D rb, Transform trans, float speed = 5f, float rotateSpeed = 200f)
            => rb.FollowPoint2D(trans.position, speed, rotateSpeed);

        /// <summary>Steer toward a world-space XY target. Call from FixedUpdate.</summary>
        public static void FollowPoint2D(this Rigidbody2D rb, Vector2 worldPosition, float speed = 5f, float rotateSpeed = 200f)
        {
            Vector2 forward = rb.transform.up;
            Vector2 direction = (worldPosition - rb.position).normalized;
            rb.angularVelocity = Vector3.Cross(forward, direction).z * rotateSpeed;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = forward * speed;
#else
            rb.velocity = forward * speed;
#endif
        }

        /// <summary> 
        /// Smoothly translates the GameObject up. 
        /// <param name="speed">Speed of translation.</param>
        /// </summary>
        public static void GoUp(this GameObject go, float speed = 1f, Space relativeTo = Space.World)
        {
            go.transform.Translate(Vector3.up * Time.deltaTime * speed, relativeTo);
        }

        /// <summary> 
        /// Smoothly translates the GameObject down.
        /// <param name="speed">Speed of translation.</param>
        /// </summary>
        public static void GoDown(this GameObject go, float speed = 1f, Space relativeTo = Space.World)
        {
            go.transform.Translate(Vector3.down * Time.deltaTime * speed, relativeTo);
        }

        /// <summary> 
        /// Smoothly translates the GameObject left.
        /// <param name="speed">Speed of translation.</param>
        /// </summary>
        public static void GoLeft(this GameObject go, float speed = 1f, Space relativeTo = Space.World)
        {
            go.transform.Translate(Vector3.left * Time.deltaTime * speed, relativeTo);
        }

        /// <summary> 
        /// Smoothly translates the GameObject right.
        /// <param name="speed">Speed of translation.</param>
        /// </summary>
        public static void GoRight(this GameObject go, float speed = 1f, Space relativeTo = Space.World)
        {
            go.transform.Translate(Vector3.right * Time.deltaTime * speed, relativeTo);
        }

        /// <summary> 
        /// Smoothly translates the GameObject forwards.
        /// <param name="speed">Speed of translation.</param>
        /// </summary>
        public static void GoForward(this GameObject go, float speed = 1f, Space relativeTo = Space.World)
        {
            go.transform.Translate(Vector3.forward * Time.deltaTime * speed, relativeTo);
        }

        /// <summary> 
        /// Smoothly translates the GameObject backwards.
        /// <param name="speed">Speed of translation.</param>
        /// </summary>
        public static void GoBackward(this GameObject go, float speed = 1f, Space relativeTo = Space.World)
        {
            go.transform.Translate(Vector3.back * Time.deltaTime * speed, relativeTo);
        }
        
        /// <summary> 
        /// Smoothly translates the Transform up. 
        /// <param name="speed">Speed of translation.</param>
        /// </summary>
        public static void GoUp(this Transform trans, float speed = 1f, Space relativeTo = Space.World)
        {
            trans.Translate(Vector3.up * Time.deltaTime * speed, relativeTo);
        }

        /// <summary> 
        /// Smoothly translates the Transform down.
        /// <param name="speed">Speed of translation.</param>
        /// </summary>
        public static void GoDown(this Transform trans, float speed = 1f, Space relativeTo = Space.World)
        {
            trans.transform.Translate(Vector3.down * Time.deltaTime * speed, relativeTo);
        }

        /// <summary> 
        /// Smoothly translates the Transform left.
        /// <param name="speed">Speed of translation.</param>
        /// </summary>
        public static void GoLeft(this Transform trans, float speed = 1f, Space relativeTo = Space.World)
        {
            trans.transform.Translate(Vector3.left * Time.deltaTime * speed, relativeTo);
        }

        /// <summary> 
        /// Smoothly translates the Transform right.
        /// <param name="speed">Speed of translation.</param>
        /// </summary>
        public static void GoRight(this Transform trans, float speed = 1f, Space relativeTo = Space.World)
        {
            trans.transform.Translate(Vector3.right * Time.deltaTime * speed, relativeTo);
        }

        /// <summary> 
        /// Smoothly translates the Transform forwards.
        /// <param name="speed">Speed of translation.</param>
        /// </summary>
        public static void GoForward(this Transform trans, float speed = 1f, Space relativeTo = Space.World)
        {
            trans.transform.Translate(Vector3.forward * Time.deltaTime * speed, relativeTo);
        }

        /// <summary> 
        /// Smoothly translates the Transform backwards.
        /// <param name="speed">Speed of translation.</param>
        /// </summary>
        public static void GoBackward(this Transform trans, float speed = 1f, Space relativeTo = Space.World)
        {
            trans.transform.Translate(Vector3.back * Time.deltaTime * speed, relativeTo);
        }
        
        /// <summary> 
        /// Smoothly rotates the GameObject right.
        /// <param name="speed">Speed of rotation.</param>
        /// </summary>
        public static void RotateRight(this GameObject trans, float speed = 1f, Space relativeTo = Space.World)
        {
            trans.transform.Rotate(Vector3.up * Time.deltaTime * speed, relativeTo);
        }
        
        /// <summary> 
        /// Smoothly rotates the GameObject left.
        /// <param name="speed">Speed of rotation.</param>
        /// </summary>
        public static void RotateLeft(this GameObject trans, float speed = 1f, Space relativeTo = Space.World)
        {
            trans.transform.Rotate(Vector3.up * Time.deltaTime * -speed, relativeTo);
        }
    }
}
