using System.Collections;
using UnityEngine;

public abstract class Ball : MonoBehaviour
{
    [HideInInspector] public static int maxPoints = 100;

    public float speed;
    public float minPower;
    public float maxPower;

    [SerializeField] private GameObject face;
    [SerializeField] private float faceOffsetY;
    [SerializeField] private float faceOffsetZ;

    [HideInInspector] public Rigidbody rb;
    [HideInInspector] public bool canLaunch = false;
    [HideInInspector] public bool canAbility = false;
    [HideInInspector] public int points = 0;                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                            
    [HideInInspector] public Vector3 currentDirection;
    [HideInInspector] public Vector3 launchDirection;
    [HideInInspector] public float power;
    [HideInInspector] public bool isEliminated;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Awake()
    {
        rb = GetComponent<Rigidbody>();

        StartCoroutine(LaunchCooldown(1));
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.tag == "Point")
        {
            points += collision.gameObject.GetComponent<Point>().amount;
        }
        if (collision.gameObject.tag == "Ball")
        {
            //Vector3 pushDirection = (collision.transform.position - transform.position).normalized;

            //collision.gameObject.GetComponent<Rigidbody>().AddForce(pushDirection + rb.linearVelocity * 10, ForceMode.Impulse);
        }
    }

    private void OnTriggerEnter(Collider collider)
    {
        if (collider.gameObject.name == "End")
        {
            if (GameplayManager.Instance.currentMode == GameplayManager.GameMode.FreeForAll)
            {
                isEliminated = true;


                if (gameObject.name == "Player Ball")
                {
                    UIManager.Instance.loseScreen.SetActive(true);
                    UIManager.Instance.Pause();
                }
                else
                {
                    GameplayManager.Instance.numEliminated++;

                    if (GameplayManager.Instance.numEliminated >= 5)
                    {
                        UIManager.Instance.winScreen.SetActive(true);
                        UIManager.Instance.Pause();
                    }
                }
            }
            else if (GameplayManager.Instance.currentMode == GameplayManager.GameMode.Team)
            {
                BallSpawner.Instance.balls.Add(gameObject);
                if (BallSpawner.Instance.spawningBall == null)
                {
                    BallSpawner.Instance.spawningBall = StartCoroutine(BallSpawner.Instance.RespawnBall());
                }
            }

            face.SetActive(false);
            gameObject.SetActive(false);
        }
    }

    private void OnTriggerStay(Collider collider)
    {
        if (collider.gameObject.tag == "Deadzone")
        {
            canLaunch = false;
        }
    }

    private void OnTriggerExit(Collider collider)
    {
        if (collider.gameObject.tag == "Deadzone")
        {
            canLaunch = true;
        }
    }

    public void Launch(Vector3 launchDirection, float power, bool useCooldown = true)
    {
        rb.linearVelocity = launchDirection * power * speed;
        //rb.AddForce(launchDirection * power * speed, ForceMode.Impulse);

        if (useCooldown)
        {
            StartCoroutine(LaunchCooldown(power / (maxPower - minPower) * 0.5f));
        }
    }

    public void Launch(float launchAngleInDegrees, float power, bool useCooldown = true)
    {
        float angleInRadians = launchAngleInDegrees * Mathf.Deg2Rad;

        float directionX = Mathf.Cos(angleInRadians);
        float directionZ = Mathf.Sin(angleInRadians);

        Vector3 launchDirection = new Vector3(directionX, 0, directionZ);

        rb.linearVelocity = launchDirection * power * speed;
        //rb.AddForce(launchDirection * power * speed, ForceMode.Impulse);

        if (useCooldown)
        {
            StartCoroutine(LaunchCooldown(power / (maxPower - minPower) * 0.5f));
        }
    }

    public abstract void Ability();

    public Vector3 GetCurrentDirection()
    {
        Vector3 velocity = rb.linearVelocity;
        Vector3 rollingDirection = velocity.normalized;
        Vector3 flatDirection = new Vector3(velocity.x, 0f, velocity.z).normalized;
        
        if (rollingDirection.magnitude > 0.1f && face != null)
        {
            // face
            face.SetActive(gameObject.activeSelf);
            face.transform.position = transform.position + (rollingDirection * faceOffsetZ) + new Vector3(0, faceOffsetY, 0);
            Quaternion targetRotation = Quaternion.LookRotation(rollingDirection, Vector3.up);
            face.transform.rotation = targetRotation;
        }

        return flatDirection;
    }

    public IEnumerator LaunchCooldown(float seconds) 
    {
        canLaunch = false;
        yield return new WaitForSeconds(seconds);
        canLaunch = true;
    }
}