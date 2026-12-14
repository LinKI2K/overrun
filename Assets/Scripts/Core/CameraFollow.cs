using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 相机平滑跟随角色，并把视野限制在背景场地内。
    /// 背景必须是世界坐标下的 SpriteRenderer，而不是 UI。
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] Transform target;
        [SerializeField] SpriteRenderer background;

        [Header("跟随")]
        [SerializeField] float smoothTime = 0.12f;

        Vector3 _velocity;

        void Awake()
        {
            if (target == null)
            {
                var player = FindObjectOfType<PlayerController>();
                if (player != null) target = player.transform;
            }

            if (background == null)
            {
                var bg = GameObject.Find("ArenaBackground");
                if (bg != null) background = bg.GetComponent<SpriteRenderer>();
            }
        }

        void LateUpdate()
        {
            if (target == null) return;

            var cam = GetComponent<Camera>();
            if (cam == null) return;

            var desired = target.position;

            if (background != null)
            {
                var extents = background.bounds.extents;
                var half = new Vector2(
                    cam.orthographicSize * cam.aspect,
                    cam.orthographicSize
                );

                desired.x = Mathf.Clamp(desired.x, -extents.x + half.x, extents.x - half.x);
                desired.y = Mathf.Clamp(desired.y, -extents.y + half.y, extents.y - half.y);
            }

            var current = transform.position;
            var next = Vector3.SmoothDamp(
                new Vector3(current.x, current.y, 0f),
                new Vector3(desired.x, desired.y, 0f),
                ref _velocity,
                smoothTime,
                Mathf.Infinity,
                Time.deltaTime
            );

            transform.position = new Vector3(next.x, next.y, current.z);
        }
    }
}
