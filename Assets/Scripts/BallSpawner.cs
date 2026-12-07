using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BallSpawner : MonoBehaviour
{
    public static BallSpawner Instance { get; private set; }

    public List<GameObject> balls;

    [HideInInspector] public Coroutine spawningBall;

    private int randomIndex = 0;
    private int randomMax;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        randomMax = balls.Count;

        if (GameplayManager.Instance.currentMode == GameplayManager.GameMode.FreeForAll)
        {
            spawningBall = StartCoroutine(SpawnRandomBall(randomIndex));
        }
    }

    public IEnumerator SpawnRandomBall(int randomIndex)
    {
        yield return new WaitForSeconds(1);

        AudioManager.Instance.spawnSound.Play();
        balls[randomIndex].SetActive(true);
        balls[randomIndex].transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z);
        balls[randomIndex].GetComponent<Ball>().Launch(90, Random.Range(50f, 80f), false);
        balls.RemoveAt(randomIndex);
        randomMax--;

        if (randomMax > 0)
        {
            spawningBall = StartCoroutine(SpawnRandomBall(Random.Range(0, randomMax)));
        }
        else if (balls.Count > 0)
        {
            spawningBall = StartCoroutine(RespawnBall());
        }
        else
        {
            spawningBall = null;
        }
    }

    public IEnumerator RespawnBall()
    {
        yield return new WaitForSeconds(1);

        AudioManager.Instance.spawnSound.Play();
        balls[0].SetActive(true);
        balls[0].transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z);
        balls[0].GetComponent<Ball>().Launch(90, Random.Range(50f, 100f), false);
        balls.RemoveAt(0);

        if (balls.Count > 0)
        {
            spawningBall = StartCoroutine(RespawnBall());
        }
        else
        {
            spawningBall = null;
        }
    }
}