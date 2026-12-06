using UnityEngine;

[DefaultExecutionOrder(-100)]
public class TeamMember : MonoBehaviour
{
    public Ball ball;
    public TeamManager team;
    public int teamId = -1;
    public bool isTemporary;
    public bool isPlayer;
    public bool inDeadzone;
    public int totalPointsEarned;
    public int knocks;

    public TeamMember lastHitter;
    public float lastHitTime;

    public Transform chosenPickup;
    public Transform assignedPickup;
    public float assignedUntil;

    public TeamMember harassTarget;
    public float harassUntil;

    public TeamUpdate update = new TeamUpdate();

    public float reportInterval = 0.25f;
    public float overridePowerFraction = 0.7f;
    public float pickupInferRadius = 12f;

    private float reportTimer;
    private bool warnedPower;

    public bool IsActive
    {
        get { return ball != null && gameObject.activeInHierarchy && !ball.isEliminated; }
    }

    public bool HasHarassTarget
    {
        get { return harassTarget != null && harassTarget.IsActive && harassTarget.inDeadzone && Time.time < harassUntil; }
    }

    public bool IsTeammate(TeamMember other)
    {
        return other != null && other != this && team != null && other.teamId == teamId;
    }

    public bool IsEnemy(TeamMember other)
    {
        return other != null && other != this && !IsTeammate(other);
    }

    void Awake()
    {
        ball = GetComponent<Ball>();
        isPlayer = ball is PlayerBall;
    }

    void Update()
    {
        if (team == null || ball == null || ball.isEliminated || Time.timeScale <= 0f)
        {
            return;
        }

        reportTimer += Time.deltaTime;

        if (reportTimer >= reportInterval)
        {
            reportTimer = 0f;

            if (!isTemporary)
            {
                team.Report(BuildReport());
            }
        }

        ApplyTeamAction();
    }

    AgentReport BuildReport()
    {
        AgentReport report = new AgentReport();
        report.member = this;
        report.position = transform.position;
        report.canAbility = ball.canAbility;
        report.chosenPickup = InferPickup();
        report.willingToAttack = WillingToAttackNearGutter();
        report.inDeadzone = inDeadzone;
        return report;
    }

    public bool WillingToAttackNearGutter()
    {
        return IsActive && !inDeadzone && ball.canLaunch;
    }

    Transform InferPickup()
    {
        chosenPickup = null;

        if (ball.rb == null)
        {
            return null;
        }

        Vector3 velocity = ball.rb.linearVelocity;
        velocity.y = 0f;

        if (velocity.sqrMagnitude < 0.25f)
        {
            return null;
        }

        Vector3 direction = velocity.normalized;
        float bestScore = 0f;

        foreach (Transform pickup in TeamManager.Pickups)
        {
            if (pickup == null || !pickup.gameObject.activeInHierarchy)
            {
                continue;
            }

            Vector3 toPickup = pickup.position - transform.position;
            toPickup.y = 0f;
            float distance = toPickup.magnitude;

            if (distance < 0.5f || distance > pickupInferRadius)
            {
                continue;
            }

            float alignment = Vector3.Dot(direction, toPickup / distance);

            if (alignment < 0.8f)
            {
                continue;
            }

            float score = alignment / (1f + distance);

            if (score > bestScore)
            {
                bestScore = score;
                chosenPickup = pickup;
            }
        }

        return chosenPickup;
    }

    void ApplyTeamAction()
    {
        if (isPlayer || isTemporary || !ball.canLaunch || ball.rb == null)
        {
            return;
        }

        if (ball.maxPower <= ball.minPower)
        {
            if (!warnedPower)
            {
                warnedPower = true;
                Debug.LogWarning(name + ": maxPower must be greater than minPower in the Inspector, team launches are skipped for this ball", this);
            }

            return;
        }

        Vector3 target;

        if (!TryGetTarget(out target))
        {
            return;
        }

        Vector3 direction = target - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.25f)
        {
            return;
        }

        float launchPower = Mathf.Lerp(ball.minPower, ball.maxPower, overridePowerFraction);
        ball.Launch(direction.normalized, launchPower);
    }

    bool TryGetTarget(out Vector3 target)
    {
        target = Vector3.zero;

        if (HasHarassTarget)
        {
            target = harassTarget.transform.position;
            return true;
        }

        if (assignedPickup != null && Time.time < assignedUntil)
        {
            target = assignedPickup.position;
            return true;
        }

        return false;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.tag == "Point")
        {
            Point pad = collision.gameObject.GetComponent<Point>();

            if (pad != null)
            {
                totalPointsEarned += pad.amount;
            }
        }

        TeamMember other = collision.gameObject.GetComponentInParent<TeamMember>();

        if (other == null || other == this)
        {
            return;
        }

        other.lastHitter = this;
        other.lastHitTime = Time.time;

        bool sameTeam = team != null && other.teamId == teamId;

        if (sameTeam && !isTemporary && !other.isTemporary && GetInstanceID() < other.GetInstanceID())
        {
            team.ReportFriendlyBump(this, other);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.tag == "Deadzone")
        {
            inDeadzone = true;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.gameObject.tag == "Deadzone")
        {
            inDeadzone = false;

            if (team != null && ball != null && !ball.isEliminated && !isTemporary)
            {
                team.ReportEscaped(this);
            }
        }
    }

    void OnDisable()
    {
        inDeadzone = false;

        if (team != null && ball != null && ball.isEliminated && !isTemporary)
        {
            team.ReportEliminated(this);
        }
    }
}