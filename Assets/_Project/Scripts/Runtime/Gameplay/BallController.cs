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
        [SerializeField] private float moveForce = 10f;

        [Header("UI")]
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI winText;
        [SerializeField] private int targetScore = 4;

        [Header("Audio (Ball)")]
        [SerializeField] private AudioSource ballAudioSource;
        [SerializeField] private AudioClip collectClip;
        [SerializeField] private AudioClip yellowCubeClip;

        private Rigidbody _rb;
        private Vector2 _moveInput;
        private int _score;
        

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();

            // 優先使用 Inspector 指定的 AudioSource，沒有則自動抓球身上的 AudioSource
            if (ballAudioSource == null)
            {
                ballAudioSource = GetComponent<AudioSource>();
            }

            if (winText != null)
            {
                winText.text = string.Empty;
            }

            UpdateScoreText();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                _moveInput = Vector2.zero;
                return;
            }

            var horizontal = 0f;
            var vertical = 0f;

            if (keyboard.aKey.isPressed) horizontal -= 1f;
            if (keyboard.dKey.isPressed) horizontal += 1f;
            if (keyboard.sKey.isPressed) vertical -= 1f;
            if (keyboard.wKey.isPressed) vertical += 1f;

            _moveInput = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
        }

        private void FixedUpdate()
        {
            var force = new Vector3(_moveInput.x, 0f, _moveInput.y) * moveForce;
            _rb.AddForce(force, ForceMode.Force);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("PickUp"))
            {
                bool isYellow = IsYellowObject(other.gameObject);

                other.gameObject.SetActive(false);
                _score++;
                ballAudioSource.PlayOneShot(collectClip);

                if (isYellow && yellowCubeClip != null)
                {
                    PlayBallSound(yellowCubeClip);
                }
                else
                {
                    PlayBallSound(collectClip);
                }

                UpdateScoreText();
            }
        }

        private bool IsYellowObject(GameObject obj)
        {
            var renderer = obj.GetComponentInChildren<Renderer>();
            if (renderer == null || renderer.sharedMaterial == null)
            {
                return false;
            }

            var mat = renderer.sharedMaterial;
            Color c = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;

            return c.r > 0.65f && c.g > 0.65f && c.b < 0.35f;
        }

        private void PlayBallSound(AudioClip clip)
        {
            if (ballAudioSource != null && clip != null)
            {
                ballAudioSource.PlayOneShot(clip);
            }
        }

        private void UpdateScoreText()
        {
            if (scoreText != null)
            {
                scoreText.text = "Score: " + _score;
            }
        
        
            if (_score >= targetScore && winText != null)
            {
                winText.text = "You Win!";
            }
        }
    }
}