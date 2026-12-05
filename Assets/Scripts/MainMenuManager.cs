using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    public static MainMenuManager Instance { get; private set; }

    public Button quitButton;

    [SerializeField] private GameObject mainScreen;
    [SerializeField] private GameObject gameModeScreen;
    [SerializeField] private GameObject creditsScreen;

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

    // Buttons
    public void PlayButton()
    {
        mainScreen.SetActive(false);
        gameModeScreen.SetActive(true);
    }

    public void CreditsButton()
    {
        mainScreen.SetActive(false);
        creditsScreen.SetActive(true);
    }

    public void QuitButton()
    {
        Application.Quit();
    }

    public void FreeForAllButton()
    {
        SceneManager.LoadScene(1);
    }

    public void TeamButton()
    {
        SceneManager.LoadScene(2);
    }

    public void BackButton()
    {
        mainScreen.SetActive(true);
        gameModeScreen.SetActive(false);
        creditsScreen.SetActive(false);
    }
}