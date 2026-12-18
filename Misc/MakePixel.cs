using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BFL
{
    public class MakePixel : MonoBehaviour
    {
        public Camera cam;
        public GameObject cube;
        Texture2D texture;
        MeshRenderer Renderer;
        bool makePixelActive;
        Vector3 pos, cubeScale, scale;
        [Min(0.001f)] public float CubeSize = 1f;

        /// <summary>Caches texture, geometry and pixel dimensions.</summary>
        void Start()
        {
            cam = GetComponent<Camera>();
            Renderer = GetComponent<MeshRenderer>();
            texture = Renderer.material.mainTexture as Texture2D;

            pos = transform.position;
            cubeScale = Vector3.one * Mathf.Max(0.001f, CubeSize);
            scale = transform.localScale;
        }

        /// <summary>Starts pixel generation when Space is pressed.</summary>
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space) && !makePixelActive)
            {
                makePixelActive = true;
                StartCoroutine(MakePixelCoroutine());
            }
        }

        /// <summary>Samples the hit texture and spawns a colored cube at the hit point.</summary>
        void Paint(Vector3 rayPos)
        {
            RaycastHit hit;
            if (!Physics.Raycast(rayPos, Vector3.forward, out hit, 3f))
                return;

            Vector2 pixelUV = hit.textureCoord;
            pixelUV.x *= texture.width;
            pixelUV.y *= texture.height;
            Color color = texture.GetPixel((int)pixelUV.x, (int)pixelUV.y);
            //ColorControl(hit.textureCoord);
            GameObject cube_ = Instantiate(cube, hit.point, Quaternion.identity);
            cube_.transform.localScale = cubeScale * 2f;
            StartCoroutine(AnimatePixel(cube_.transform));
            cube_.GetComponent<MeshRenderer>().material.color = color;
        }

        /// <summary>Animates a generated cube down to its configured scale.</summary>
        private IEnumerator AnimatePixel(Transform pixel)
        {
            for (float elapsed = 0f; pixel && elapsed < 2f; elapsed += Time.deltaTime)
            {
                float t = elapsed / 2f;
                float offset = Mathf.Pow(2f, -10f * t) * Mathf.Cos(t * 2f * Mathf.PI / 0.3f);
                pixel.localScale = cubeScale * (1f + offset);
                yield return null;
            }
            if (pixel) pixel.localScale = cubeScale;
        }

        /// <summary>Stops pixel generation and releases the running flag.</summary>
        private void OnDisable()
        {
            StopAllCoroutines();
            makePixelActive = false;
        }

        /// <summary>Tests whether the ray hits a non-white, non-transparent pixel.</summary>
        bool ColorControl(Vector3 rayPos)
        {
            RaycastHit hit;
            if (!Physics.Raycast(rayPos, Vector3.forward, out hit, 3f))
                return false;

            Vector2 pixelUV = hit.textureCoord;
            pixelUV.x *= texture.width;
            pixelUV.y *= texture.height;
            Color color = texture.GetPixel((int)pixelUV.x, (int)pixelUV.y);
            if (color != Color.white && color != Color.clear)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <summary>Scans the textured surface in batches and generates cubes for matching pixels.</summary>
        IEnumerator MakePixelCoroutine()
        {
            yield return new WaitForSeconds(1f);
            Vector3 rayPos = pos;
            rayPos.y += scale.y * 5 - (cubeScale.y / 2);
            rayPos.x -= scale.x * 5 - (cubeScale.x / 2);
            rayPos.z -= 1f;
            //Instantiate(cube,pos,Quaternion.identity);
            int samples = 0;
            while (true)
            {
                if (ColorControl(rayPos))
                {
                    Paint(rayPos);
                    yield return new WaitForSeconds(0.001f);
                }

                if (++samples % 256 == 0) yield return null;
                rayPos.x += cubeScale.x;
                if (rayPos.x >= pos.x + scale.x * 5)
                {
                    rayPos.x = pos.x;
                    rayPos.x -= scale.x * 5 - (cubeScale.x / 2);
                    rayPos.y -= cubeScale.y;
                }

                if (rayPos.y < pos.y - (scale.y * 5 - (cubeScale.y / 2)))
                {
                    makePixelActive = false;
                    break;
                }
            }
        }
    }
}
