using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BallSpawner : MonoBehaviour
{
    [SerializeField] private List<GameObject> balls;

    private int randomIndex = 0;
    private int randomMax;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        randomMax = balls.Count;
        StartCoroutine(SpawnRandomBall(randomIndex));
    }

    public IEnumerator SpawnRandomBall(int randomIndex)
    {
        balls[randomIndex].SetActive(true);
        balls[randomIndex].transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z);
        balls[randomIndex].GetComponent<Ball>().Launch(90, Random.Range(20f, 60f), false);
        balls.RemoveAt(randomIndex);

        if (randomMax > 0)
        {
            yield return new WaitForSeconds(1);
            randomMax--;
            StartCoroutine(SpawnRandomBall(Random.Range(0, randomMax)));
        }
    }
}