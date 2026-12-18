namespace BFL.UI
{
    using System.Collections.Generic;
    using UnityEngine;

    [ExecuteInEditMode]
    public class SpriteScaler : MonoBehaviour
    {
        [SerializeField] private float baseRatio = 0.75f;
        [HideInInspector] [SerializeField] private float baseRatioOld = 0.0f;

        [Range(0, 1)] [SerializeField] private float Height_Width = 1;
        [HideInInspector] [SerializeField] private float Height_WidthOld = 1;

        [SerializeField] private float additionalScale = 1;
        [HideInInspector] [SerializeField] private float additionalScaleOld = 1;

        [SerializeField] private bool useLerpScale = false;
        private bool previousUseLerpScale;

        #region temp vars

        [SerializeField] private float currRatio;
        private int width = 0;
        private int height = 0;
        private float sc = 1f;
        private bool debug = false;

        [SerializeField] private float lerpRatio = 1;
        [SerializeField] private float lerpScale = 1;

        private float lerpRatioOld = 1;
        private float lerpScaleOld = 1;

        #endregion temp vars

        #region regular

        /// <summary>Applies the initial scale.</summary>
        void Start()
        {
            SetScale();
        }

        /// <summary>Checks for screen or settings changes.</summary>
        void Update()
        {
            SetScale();
        }

        #endregion regular

        /// <summary>Updates the sprite scale when the reference or screen ratio changes.</summary>
        void SetScale()
        {
            #region validate

            Height_Width = Mathf.Clamp01(Height_Width);
            additionalScale = Mathf.Max(0f, additionalScale);
            baseRatio = Mathf.Clamp(baseRatio, 0.3f, 2.5f);
            lerpRatio = Mathf.Clamp(lerpRatio, 0.3f, 2.5f);
            lerpScale = Mathf.Clamp(lerpScale, 0.3f, 2.5f);

            #endregion validate

            bool modeChanged = previousUseLerpScale != useLerpScale;
            previousUseLerpScale = useLerpScale;
            if (!useLerpScale)
            {
                if (modeChanged || width != Screen.width || height != Screen.height || baseRatio != baseRatioOld ||
                    Height_Width != Height_WidthOld || additionalScaleOld != additionalScale)
                {
                    width = Screen.width;
                    height = Screen.height;
                    currRatio = width / (float)height;
                    Height_WidthOld = Height_Width;
                    additionalScaleOld = additionalScale;
                    baseRatioOld = baseRatio;
                    BaseScale();
                }
            }

            else
            {
                if (modeChanged || width != Screen.width || height != Screen.height || baseRatio != baseRatioOld ||
                    Height_Width != Height_WidthOld || additionalScaleOld != additionalScale ||
                    lerpRatio != lerpRatioOld || lerpScale != lerpScaleOld)
                {
                    width = Screen.width;
                    height = Screen.height;
                    currRatio = width / (float)height;
                    Height_WidthOld = Height_Width;
                    additionalScaleOld = additionalScale;
                    baseRatioOld = baseRatio;
                    lerpRatioOld = lerpRatio;
                    lerpScaleOld = lerpScale;
                    LerpScale();
                }
            }


            if (debug)
                Debug.Log("width: " + width + " ; height: " + height + " ;baseW/baseH: " + baseRatio + "currW/currH: " +
                          currRatio + " ;scale: " + sc);
        }

        /// <summary>Computes uniform scale from the current and reference aspect ratios.</summary>
        void BaseScale()
        {
            sc = currRatio / baseRatio;
            sc = (sc >= 1)
                ? Mathf.Lerp(1, sc, Height_Width) * additionalScale
                : Mathf.Lerp(sc, 1, Height_Width) * additionalScale;
            gameObject.transform.localScale = new Vector3(sc, sc, sc);
        }

        /// <summary>Interpolates the scale between the configured aspect-ratio anchors.</summary>
        void LerpScale()
        {
            float span = lerpRatio - baseRatio;
            float t = Mathf.Approximately(span, 0f) ? 0f : (currRatio - baseRatio) / span;
            sc = Mathf.LerpUnclamped(1f, lerpScale, t) * additionalScale;
            gameObject.transform.localScale = new Vector3(sc, sc, sc);
        }
    }

    public class LerpScale
    {
        public float scale = 1;
        public Vector3 offset = Vector3.zero;

        /// <summary>Compares two scale settings by scale and offset.</summary>
        public static bool operator ==(LerpScale lS1, LerpScale lS2)
        {
            return ReferenceEquals(lS1, lS2) || (!(lS1 is null) && lS1.Equals(lS2));
        }

        /// <summary>Compares two scale settings by scale and offset.</summary>
        public static bool operator !=(LerpScale lS1, LerpScale lS2)
        {
            return !(lS1 == lS2);
        }

        /// <summary>Returns a hash consistent with Equals.</summary>
        public override int GetHashCode()
        {
            return (scale.GetHashCode() * 397) ^ offset.GetHashCode();
        }

        /// <summary>Tests equality using the same semantics as the type's comparison contract.</summary>
        public override bool Equals(object obj)
        {
            return obj is LerpScale other && scale.Equals(other.scale) && offset.Equals(other.offset);
        }
    }
}


