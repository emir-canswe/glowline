using Akim.Core;
using Akim.Player;
using Akim.Utils;
using UnityEngine;

namespace Akim.Feel
{

    /// <summary>Kamerayi oyuncuya yumusak takip ettirir. Sarsinti ayri bir katman olarak eklenir.</summary>
    public class CameraFollow : MonoBehaviour
    {
        [Tooltip("Kucuk deger = daha sıkı takip.")]
        public float smoothing = 0.00002f;
        [Tooltip("Hareket yonune dogru kamerayi hafif kaydirir (ileriyi gosterir).")]
        public float lookAhead = 0.12f;

        PlayerController player;
        Transform tf;
        Vector2 current;

        void Awake()
        {
            tf = transform;
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<CameraFollow>() == this) Services.Unregister<CameraFollow>();
        }

        void Start()
        {
            player = Services.Get<PlayerController>();
            if (player != null) current = player.Position;
        }

        public void SnapToPlayer()
        {
            if (player == null) player = Services.Get<PlayerController>();
            if (player == null) return;
            current = player.Position;
            tf.position = new Vector3(current.x, current.y, tf.position.z);
        }

        void LateUpdate()
        {
            if (player == null) player = Services.Get<PlayerController>();
            if (player == null) return;

            Vector2 target = player.Position + player.Velocity * lookAhead;
            current = Mathx.Damp(current, target, smoothing, Mathf.Min(Time.deltaTime, 1f / 30f));
            tf.position = new Vector3(current.x, current.y, tf.position.z);
        }

        public Vector2 BasePosition => current;
    }
}
