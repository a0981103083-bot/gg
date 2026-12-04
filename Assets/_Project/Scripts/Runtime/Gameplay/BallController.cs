using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Scripts.Runtime.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(AudioSource))]
    public class BallController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveForce = 25f;
        [Tooltip("當輸入方向與目前移動方向相反時，額外增強的推力倍率，讓轉向更靈敏")]
        [SerializeField] private float turnAssist = 1.5f;
        [Tooltip("放開按鍵時的額外減速倍率，讓停下更順暢")]
        [SerializeField] private float stopDamping = 2f;

        [Header("UI")]
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI winText;
        [SerializeField] private int targetScore = 4;

        [Header("Audio (Ball)")]
        [SerializeField] private AudioSource ballAudioSource;
        [SerializeField] private AudioClip collectClip;
        [SerializeField] private AudioClip yellowCubeClip;
        [Tooltip("勝利時播放的音效（Assets/_Project/Audio/WinJingle.wav）")]
        [SerializeField] private AudioClip winClip;

        private Rigidbody _rb;
        private Vector2 _moveInput;
        private int _score;
        private bool _hasWon;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private readonly System.Collections.Generic.List<GameObject> _allPickUps = new System.Collections.Generic.List<GameObject>();

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _startPosition = transform.position;
            _startRotation = transform.rotation;

            // 場景啟動時所有 PickUp 都是活著的，先記錄起來，Reset 時才能重新啟用
            foreach (var go in GameObject.FindGameObjectsWithTag("PickUp"))
            {
                _allPickUps.Add(go);
            }

            if (ballAudioSource == null)
            {
                ballAudioSource = GetComponent<AudioSource>();
            }

            if (winText != null)
            {
                winText.text = string.Empty;
            }

            UpdateScoreUI();
        }

        private void Update()
        {
            if (_hasWon)
            {
                _moveInput = Vector2.zero;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                _moveInput = Vector2.zero;
                return;
            }

            // 按 R 重新開始本關（隨時可用，含勝利後）
            if (keyboard.rKey.wasPressedThisFrame)
            {
                ResetLevel();
                return;
            }

            if (_hasWon)
            {
                _moveInput = Vector2.zero;
                return;
            }

            var horizontal = 0f;
            var vertical = 0f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) vertical -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) vertical += 1f;

            _moveInput = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
        }

        private void FixedUpdate()
        {
            if (_hasWon || _rb == null) return;

            Vector3 desiredDir = new Vector3(_moveInput.x, 0f, _moveInput.y);

            // Unity 6 使用 linearVelocity；舊版 Unity 可改用 _rb.velocity
            Vector3 horizontalVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);

            if (desiredDir.sqrMagnitude > 0.001f)
            {
                float currentMultiplier = 1f;

                // 若球目前有速度，且輸入方向與速度方向呈鈍角（代表在轉向或煞車回推）
                if (horizontalVel.sqrMagnitude > 0.05f)
                {
                    float alignment = Vector3.Dot(desiredDir.normalized, horizontalVel.normalized);
                    if (alignment < 0f)
                    {
                        // alignment 越接近 -1 代表越是反向，額外給推力讓起步/轉向更順
                        currentMultiplier += (-alignment) * turnAssist;
                    }
                }

                _rb.AddForce(desiredDir * (moveForce * currentMultiplier), ForceMode.Acceleration);
            }
            else if (horizontalVel.sqrMagnitude > 0.001f && stopDamping > 0f)
            {
                // 沒有輸入時給予反向減速，避免過度滑行
                Vector3 brakeForce = -horizontalVel * stopDamping;
                _rb.AddForce(brakeForce, ForceMode.Acceleration);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_hasWon) return;
            if (!other.CompareTag("PickUp")) return;

            bool isYellow = IsYellowObject(other.gameObject);
            other.gameObject.SetActive(false);

            PlayCollectSound(isYellow);
            AddScore(1);
        }

        private void PlayCollectSound(bool isYellow)
        {
            if (isYellow && yellowCubeClip != null)
            {
                PlayBallSound(yellowCubeClip);
            }
            else
            {
                PlayBallSound(collectClip);
            }
        }

        private void AddScore(int amount)
        {
            _score += amount;
            UpdateScoreUI();

            if (!_hasWon && _score >= targetScore)
            {
                HandleWin();
            }
        }

        private void HandleWin()
        {
            _hasWon = true;
            _moveInput = Vector2.zero;

            if (_rb != null)
            {
                // Unity 6 使用 linearVelocity；舊版 Unity 可改用 _rb.velocity
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }

            if (winText != null)
            {
                winText.text = "You Win!";
            }

            PlayBallSound(winClip);
        }

        /// <summary>按 R 重新開始本關：球回起點、分數歸零、PickUp 全部復活、障礙物歸位。</summary>
        private void ResetLevel()
        {
            _score = 0;
            _hasWon = false;
            _moveInput = Vector2.zero;

            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }

            transform.SetPositionAndRotation(_startPosition, _startRotation);

            foreach (var pickUp in _allPickUps)
            {
                if (pickUp != null)
                {
                    pickUp.SetActive(true);
                }
            }

            foreach (var mover in FindObjectsByType<ObstacleMover>(FindObjectsSortMode.None))
            {
                mover.ResetToStart();
            }

            if (winText != null)
            {
                winText.text = string.Empty;
            }

            UpdateScoreUI();
        }

        private void UpdateScoreUI()
        {
            if (scoreText != null)
            {
                scoreText.text = $"Score: {_score}";
            }
        }

        private bool IsYellowObject(GameObject obj)
        {
            var targetRenderer = obj.GetComponentInChildren<Renderer>();
            if (targetRenderer == null || targetRenderer.sharedMaterial == null)
            {
                return false;
            }

            var mat = targetRenderer.sharedMaterial;
            Color color = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;

            return color.r > 0.65f && color.g > 0.65f && color.b < 0.35f;
        }

        private void PlayBallSound(AudioClip clip)
        {
            if (ballAudioSource != null && clip != null)
            {
                ballAudioSource.PlayOneShot(clip);
            }
        }
    }
}
