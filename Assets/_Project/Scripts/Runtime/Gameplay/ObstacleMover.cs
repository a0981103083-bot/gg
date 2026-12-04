using UnityEngine;

namespace _Project.Scripts.Runtime.Gameplay
{
    /// <summary>
    /// 慢速來回移動的障礙物。使用 Kinematic Rigidbody + MovePosition，
    /// 碰到玩家球只會推開球，不會造成傷害或死亡。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ObstacleMover : MonoBehaviour
    {
        [Header("Movement")]
        [Tooltip("移動軸向（世界座標方向，通常只填一軸）")]
        [SerializeField] private Vector3 moveAxis = Vector3.right;

        [Tooltip("單側行程距離（從起點出發的最大距離，公尺）")]
        [SerializeField] private float distance = 6f;

        [Tooltip("移動速度（公尺/秒），Normal 難度建議 1.5 ~ 2.5")]
        [SerializeField] private float speed = 2f;

        [Tooltip("抵達端點後的停留時間（秒），讓玩家有節奏可抓")]
        [SerializeField] private float pauseAtEnds = 0.4f;

        private Rigidbody _rb;
        private Vector3 _startPosition;
        private float _elapsed;
        private bool _paused;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _startPosition = transform.position;
            moveAxis = moveAxis.sqrMagnitude > 0.0001f ? moveAxis.normalized : Vector3.right;
        }

        private void FixedUpdate()
        {
            if (_paused)
            {
                _elapsed += Time.fixedDeltaTime;
                if (_elapsed >= pauseAtEnds)
                {
                    _elapsed = 0f;
                    _paused = false;
                }
                return;
            }

            _elapsed += Time.fixedDeltaTime;

            // 完整餘弦往返：t 由 0 → 1 時，offset 從 0 到 distance 再回到 0
            float cycle = (distance * 4f) / Mathf.Max(speed, 0.01f); // 去回共 2 × 2×distance
            float t = _elapsed / cycle;

            if (t >= 1f)
            {
                _elapsed = 0f;
                _paused = true;
                _rb.MovePosition(_startPosition);
                return;
            }

            float offset = distance * 0.5f * (1f - Mathf.Cos(t * Mathf.PI * 2f));
            Vector3 target = _startPosition + moveAxis * offset;
            _rb.MovePosition(target);
        }

        /// <summary>讓障礙物回到起點並重新開始（關卡重置時可呼叫）。</summary>
        public void ResetToStart()
        {
            _elapsed = 0f;
            _paused = false;
            _rb.position = _startPosition;
            transform.position = _startPosition;
        }
    }
}
