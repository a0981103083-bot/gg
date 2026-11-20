using UnityEngine;

namespace _Project.Scripts.Runtime.UI
{
    [RequireComponent(typeof(AudioSource))]
    public class MusicPlayer : MonoBehaviour
    {
        private static MusicPlayer _instance;

        [SerializeField] private AudioClip bgmClip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

        private AudioSource _audioSource;
        private bool _isMuted;
        private float _volumeBeforeMute = 0.5f;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            _audioSource = GetComponent<AudioSource>();
            _audioSource.loop = true;
            _audioSource.playOnAwake = false;
            _audioSource.volume = volume;
            _volumeBeforeMute = volume;

            if (bgmClip != null && _audioSource.clip != bgmClip)
            {
                _audioSource.clip = bgmClip;
                _audioSource.Play();
            }
            else if (_audioSource.clip != null && !_audioSource.isPlaying)
            {
                _audioSource.Play();
            }
        }

        public void SetVolume(float newVolume)
        {
            volume = Mathf.Clamp01(newVolume);
            _isMuted = volume <= 0.0001f;

            if (!_isMuted)
            {
                _volumeBeforeMute = volume;
            }

            if (_audioSource != null)
            {
                _audioSource.volume = volume;
            }
        }

        public void ToggleMute()
        {
            if (_isMuted)
            {
                SetVolume(_volumeBeforeMute > 0.0001f ? _volumeBeforeMute : 0.5f);
            }
            else
            {
                _volumeBeforeMute = volume > 0.0001f ? volume : 0.5f;
                SetVolume(0f);
            }
        }
    }
}
