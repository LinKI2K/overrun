using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 冰原长卷横向无缝滚动。
    /// Quad 尺寸和贴图 tiling 会按主相机视野重算，保证不同分辨率下不拉伸、不露边。
    /// </summary>
    public class IcefieldScroll : MonoBehaviour
    {
        [Header("滚动")]
        [SerializeField, Range(0f, 0.2f)] float speed = 0.03f;

        Camera _camera;
        Material _material;

        void Awake()
        {
            _camera = Camera.main;
            _material = GetComponent<Renderer>().material;
        }

        void LateUpdate()
        {
            if (_camera == null || _material == null || _material.mainTexture == null) return;

            float height = _camera.orthographicSize * 2f;
            float width = height * _camera.aspect;
            float textureAspect = _material.mainTexture.width / (float)_material.mainTexture.height;
            float fullWidth = height * textureAspect;

            transform.localScale = new Vector3(width, height, 1f);
            _material.mainTextureScale = new Vector2(width / fullWidth, 1f);
            _material.mainTextureOffset = new Vector2(Mathf.Repeat(Time.time * speed, 1f), 0f);
        }
    }
}
