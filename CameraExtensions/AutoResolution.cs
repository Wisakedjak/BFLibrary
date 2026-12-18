using UnityEngine;

namespace BFL.CameraExtensions
{
    public class AutoResolution : MonoBehaviour
    {
        public int setWidth = 1440;
        public int setHeight = 2560;
        
        /// <summary>Applies the configured resolution at startup.</summary>
        private void Start()
        {
            SetResolution();
        }

        /// <summary>Requests the target width and fits the camera viewport to the target aspect.</summary>
        public void SetResolution()
        {
            int deviceWidth = Screen.width;
            int deviceHeight = Screen.height;
            
            Camera camera = GetComponent<Camera>();
            if (!camera) camera = Camera.main;
            if (!camera || setWidth <= 0 || setHeight <= 0 || deviceWidth <= 0 || deviceHeight <= 0) return;

            Screen.SetResolution(setWidth, (int)(((float)deviceHeight / deviceWidth) * setWidth), true);
            
            if ((float)setWidth / setHeight < (float)deviceWidth / deviceHeight)
            {
                float newWidth = ((float)setWidth / setHeight) / ((float)deviceWidth / deviceHeight);
                camera.rect = new Rect((1f - newWidth) / 2f, 0f, newWidth, 1f);
            }
            else
            {
                float newHeight = ((float)deviceWidth / deviceHeight) / ((float)setWidth / setHeight);
                camera.rect = new Rect(0f, (1f - newHeight) / 2f, 1f, newHeight); // 새로운 Rect 적용
            }
        }
    }
}
