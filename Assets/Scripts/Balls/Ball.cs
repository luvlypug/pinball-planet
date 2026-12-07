using System.Collections;
using UnityEngine;

public abstract class Ball : MonoBehaviour
{
    public bool isPlayer;
    public float speed;
    public float minPower;
    public float maxPower;

    public Renderer outlineRenderer;
    public GameObject face;

    [SerializeField] private float faceOffsetY;
    [SerializeField] private float faceOffsetZ;

    [HideInInspector] public Rigidbody rb;
    [HideInInspector] public Coroutine launchCooldown;
    [HideInInspector] public bool inDeadzone = false;
    [HideInInspector] public bool canLaunch = false;
    [HideInInspector] public bool canAbility = false;
    [HideInInspector] public static int maxPoints = 100;
    [HideInInspector] public int points = 0;
    [HideInInspector] public Vector3 currentDirection;
    [HideInInspector] public Vector3 launchDirection;
    [HideInInspector] public float power;
    [HideInInspector] public bool isEliminated;

    public void Awake()
    {
        rb = GetComponent<Rigidbody>();

        launchCooldown = StartCoroutine(LaunchCooldown(1));
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.tag == "Point")
        {
            points += collision.gameObject.GetComponent<Point>().amount;
        }
        if (isPlayer)
        {
            if (collision.gameObject.tag == "Ball")
            {
                AudioManager.Instance.playerBallCollisionSound.Play();
            }
            else
            {
                AudioManager.Instance.playerEnvironmentCollisionSound.Play();
            }
        }
        else
        {
            if (collision.gameObject.tag == "Ball")
            {
                AudioManager.Instance.ballCollisionSound.Play();
            }
            else
            {
                AudioManager.Instance.environmentCollisionSound.Play();
            }
        }
    }

    private void OnTriggerEnter(Collider collider)
    {
        if (collider.gameObject.tag == "Deadzone")
        {
            inDeadzone = true;
        }
        if (collider.gameObject.name == "End")
        {
            AudioManager.Instance.eliminateSound.Play();

            if (GameplayManager.Instance.currentMode == GameplayManager.GameMode.FreeForAll)
            {
                isEliminated = true;

                if (gameObject.name == "Player Ball")
                {
                    AudioManager.Instance.loseSound.Play();
                    UIManager.Instance.loseScreen.SetActive(true);
                    UIManager.Instance.Pause();
                }
                else
                {
                    GameplayManager.Instance.remainingOpponents.Remove(gameObject);

                    if (GameplayManager.Instance.remainingOpponents.Count == 0)
                    {
                        AudioManager.Instance.winSound.Play();
                        UIManager.Instance.winScreen.SetActive(true);
                        UIManager.Instance.Pause();
                    }
                }
            }
            else if (GameplayManager.Instance.currentMode == GameplayManager.GameMode.Team)
            {
                isEliminated = true;
                BallSpawner.Instance.balls.Add(gameObject);
            }

            if (face != null)
            {
                face.SetActive(false);
            }

            gameObject.SetActive(false);
        }
    }

    private void OnTriggerStay(Collider collider)
    {
        if (collider.gameObject.tag == "Deadzone")
        {
            inDeadzone = true;
        }
    }

    private void OnTriggerExit(Collider collider)
    {
        if (collider.gameObject.tag == "Deadzone")
        {
            inDeadzone = false;

            if (launchCooldown == null)
            {
                canLaunch = true;
            }
        }
    }

    private void LateUpdate()
    {
        if (inDeadzone)
        {
            canLaunch = false;
        }
    }

    public void Launch(Vector3 launchDirection, float power, bool useCooldown = true)
    {
        if (isPlayer)
        {
            AudioManager.Instance.playerLaunchSound.Play();
        }
        else
        {
            AudioManager.Instance.launchSound.Play();
        }

        rb.linearVelocity = launchDirection * power * speed;

        if (useCooldown)
        {
            if (isPlayer)
            {
                launchCooldown = StartCoroutine(LaunchCooldown(power / (maxPower - minPower) * 0.5f));
            }
            else
            {
                launchCooldown = StartCoroutine(LaunchCooldown(power / (maxPower - minPower) * 1.5f));
            }
        }
    }

    public void Launch(float launchAngleInDegrees, float power, bool useCooldown = true)
    {
        if (isPlayer)
        {
            AudioManager.Instance.playerLaunchSound.Play();
        }
        else
        {
            AudioManager.Instance.launchSound.Play();
        }


        float angleInRadians = launchAngleInDegrees * Mathf.Deg2Rad;

        float directionX = Mathf.Cos(angleInRadians);
        float directionZ = Mathf.Sin(angleInRadians);

        Vector3 launchDirection = new Vector3(directionX, 0, directionZ);

        rb.linearVelocity = launchDirection * power * speed;

        if (useCooldown)
        {
            if (isPlayer)
            {
                launchCooldown = StartCoroutine(LaunchCooldown(power / (maxPower - minPower) * 0.5f));
            }
            else
            {
                launchCooldown = StartCoroutine(LaunchCooldown(power / (maxPower - minPower) * 1.5f));
            }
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

        launchCooldown = null;
        canLaunch = true;
    }
}