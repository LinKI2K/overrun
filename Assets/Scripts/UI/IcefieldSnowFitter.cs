using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 让雪花发射区始终贴住当前相机顶部，宽度跟随相机视野。
    /// StartScene 相机固定，但分辨率变化时发射区也要跟着铺满屏宽。
    /// </summary>
    public class IcefieldSnowFitter : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] public ParticleSystem particles;

        [Header("位置")]
        [SerializeField] float yOffset = 0.4f;

        Camera _camera;

        void Awake()
        {
            _camera = Camera.main;
            if (particles == null) particles = GetComponent<ParticleSystem>();
        }

        void Update()
        {
            if (_camera == null || particles == null) return;

            float height = _camera.orthographicSize * 2f;
            float width = height * _camera.aspect;

            var shape = particles.shape;
            shape.scale = new Vector3(width, 0f, 0f);
            transform.position = new Vector3(0f, _camera.orthographicSize + yOffset, 0f);
        }
    }
}
