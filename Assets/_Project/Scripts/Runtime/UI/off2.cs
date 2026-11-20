using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace _Project.Scripts.Runtime.UI
{
    public class SceneNavigation : MonoBehaviour
    {
        [SerializeField] private Button btnStart;
        [SerializeField] private Button btnBack;
        [SerializeField] private Button btnExit;

        [SerializeField] private string nextSceneName = "RollABall";
        [SerializeField] private string startSceneName = "3d-2"; // 改成你的開始畫面場景名稱

        private void Awake()
        {
            if (btnStart != null)
            {
                btnStart.onClick.AddListener(GoToNextScene);
            }

            if (btnBack != null)
            {
                btnBack.onClick.AddListener(GoToStartScene);
            }

            if (btnExit != null)
            {
                btnExit.onClick.AddListener(QuitGame);
            }
        }

        public void GoToNextScene()
        {
            if (string.IsNullOrWhiteSpace(nextSceneName))
            {
                Debug.LogWarning("尚未設定 Next Scene Name！");
                return;
            }

            SceneManager.LoadScene(nextSceneName);
        }

        public void GoToStartScene()
        {
            if (string.IsNullOrWhiteSpace(startSceneName))
            {
                Debug.LogWarning("尚未設定 Start Scene Name！");
                return;
            }

            SceneManager.LoadScene(startSceneName);
        }

        public void GoToScene(string sceneName)
        {
            SceneManager.LoadScene(sceneName);
        }

        public void RestartGame()
        {
            SceneManager.LoadScene(
                SceneManager.GetActiveScene().buildIndex
            );
        }

        public void QuitGame()
        {
            Debug.Log("Quit Game");
            Application.Quit();
        }
    }
}
