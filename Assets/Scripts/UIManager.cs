using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [SerializeField] private GameObject pauseScreen;
    [SerializeField] private Button quitButton;

    public GameObject winScreen;
    public GameObject loseScreen;
    public GameObject endScreen;
    public TextMeshProUGUI endText;

    [HideInInspector] public bool isPaused = false;
    [HideInInspector] public float currentTimeScale = 1;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        #if UNITY_WEBGL
            quitButton.interactable = false;
        #endif
    }

    public void OnPause()
    {
        if (!isPaused)
        {
            pauseScreen.SetActive(true);
            Pause();
        }
        else
        {
            pauseScreen.SetActive(false);
            Unpause();
        }
    }

    public void Pause()
    {
        isPaused = true;
        Time.timeScale = 0;
    }

    public void Unpause()
    {
        isPaused = false;
        Time.timeScale = currentTimeScale;
    }

    public void ReplayButton(int sceneIndex)
    {
        SceneManager.LoadScene(sceneIndex);
    }

    public void MainMenuButton()
    {
        SceneManager.LoadScene(0);
    }

    public void QuitButton()
    {
        Application.Quit();
    }
}