using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public AudioSource clickButtonSound;
    public AudioSource spawnSound;
    public AudioSource playerLaunchSound;
    public AudioSource launchSound;
    public AudioSource playerEnvironmentCollisionSound;
    public AudioSource environmentCollisionSound;
    public AudioSource playerBallCollisionSound;
    public AudioSource ballCollisionSound;
    public AudioSource playerBumperSound;
    public AudioSource bumperSound;
    public AudioSource flipperSound;
    public AudioSource maxPointsSound;
    public AudioSource playerAbilitySound;
    public AudioSource eliminateSound;
    public AudioSource winSound;
    public AudioSource loseSound;
    public AudioSource endSound;
    public AudioSource mainMenuAmbience;
    public AudioSource mainMenuMusic;
    public AudioSource gameplayMusic;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void StopAllAudio()
    {
        foreach (Transform child in transform)
        {
            if (child.TryGetComponent<AudioSource>(out AudioSource audioSource))
            {
                if (child.gameObject.name != "clickButtonSound") // Add sounds here that you want to continue playing even when all audios are stopped
                {
                    audioSource.Stop();
                }
            }
        }
    }
}