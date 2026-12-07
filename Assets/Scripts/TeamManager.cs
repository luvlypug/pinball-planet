using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TeamManager : MonoBehaviour
{
    public static List<Transform> Pickups = new List<Transform>();

    public int teamId;
    public Transform[] spawnPoints;
    public float respawnDelay = 3f;
    public int respawnsPerBall = 2;
    public int gutterKnockBonus = 50;
    public float gutterCreditWindow = 3f;
    public float auctionCooldown = 4f;
    public float harassDuration = 4f;
    public float assignDuration = 4f;
    public float endgameWindow = 30f;
    public float endgameAssignCooldown = 3f;
    public bool redirectLosers = true;
    public bool tintBalls = false;
    public Color teamColor = Color.white;
    public string displayName = "Team";

    public List<TeamMember> members = new List<TeamMember>();

    public int bonusPoints;
    public int enemyGutterKnocks;
    public int friendlyGutterLosses;
    public int friendlyBumps;
    public int gutterEscapes;

    private MatchManager match;
    private TeamManager opponent;
    private Dictionary<TeamMember, Transform> claims = new Dictionary<TeamMember, Transform>();
    private Dictionary<TeamMember, int> respawnsLeft = new Dictionary<TeamMember, int>();
    private Dictionary<TeamMember, float> auctionedUntil = new Dictionary<TeamMember, float>();
    private HashSet<TeamMember> respawning = new HashSet<TeamMember>();
    private int pendingRespawns;
    private float nextEndgameAssign;

    public int Score
    {
        get
        {
            int total = bonusPoints;

            foreach (TeamMember member in members)
            {
                if (member != null)
                {
                    total += member.totalPointsEarned;
                }
            }

            return total;
        }
    }

    public bool HasBallsLeft
    {
        get
        {
            if (pendingRespawns > 0 || members.Count == 0)
            {
                return true;
            }

            foreach (TeamMember member in members)
            {
                if (member != null && (member.ball == null || !member.ball.isEliminated))
                {
                    return true;
                }
            }

            return false;
        }
    }

    public int RespawnsLeft(TeamMember member)
    {
        int left;
        return respawnsLeft.TryGetValue(member, out left) ? left : 0;
    }

    public bool IsRespawning(TeamMember member)
    {
        return respawning.Contains(member);
    }

    public void Setup(MatchManager matchManager, TeamManager opposingTeam)
    {
        match = matchManager;
        opponent = opposingTeam;
        members.Clear();
        claims.Clear();
        respawnsLeft.Clear();
        auctionedUntil.Clear();
        respawning.Clear();
        pendingRespawns = 0;
        nextEndgameAssign = 0f;
        bonusPoints = 0;
        enemyGutterKnocks = 0;
        friendlyGutterLosses = 0;
        friendlyBumps = 0;
        gutterEscapes = 0;
    }

    public TeamMember Register(Ball ball)
    {
        if (ball == null)
        {
            return null;
        }

        TeamMember member = ball.GetComponent<TeamMember>();

        if (member == null)
        {
            member = ball.gameObject.AddComponent<TeamMember>();
        }

        member.team = this;
        member.teamId = teamId;
        member.isTemporary = false;

        int index = members.Count;
        members.Add(member);
        respawnsLeft[member] = respawnsPerBall;

        if (tintBalls)
        {
            Renderer tint = ball.GetComponentInChildren<Renderer>(true);

            if (tint != null)
            {
                tint.material.color = teamColor;
            }
        }

        PlaceAtSpawn(member, index);
        return member;
    }

    public void Report(AgentReport report)
    {
        if (report == null || report.member == null)
        {
            return;
        }

        ResolvePickup(report);
        RunGutterAuctions();
        AssignEndgamePickup();
        report.member.update = BuildUpdate(report.member);
    }

    public void ReportEliminated(TeamMember member)
    {
        if (member == null || member.isTemporary)
        {
            return;
        }

        if (match != null && !match.matchRunning)
        {
            return;
        }

        claims.Remove(member);
        friendlyGutterLosses++;

        TeamMember credit = member.lastHitter;

        if (credit != null && credit.team != null && credit.teamId != teamId && Time.time - member.lastHitTime <= gutterCreditWindow)
        {
            credit.team.AwardGutterKnock();
        }

        if (respawnsLeft.ContainsKey(member) && respawnsLeft[member] > 0)
        {
            respawnsLeft[member]--;
            pendingRespawns++;
            respawning.Add(member);
            StartCoroutine(Respawn(member));
        }

        Debug.Log("[" + Time.time.ToString("F1") + "s] TeamManager " + teamId + ": " + member.name + " eliminated, respawns left " + RespawnsLeft(member) + ", pending respawns " + pendingRespawns + ", team has balls left " + HasBallsLeft);

        ResetPlayerAim(member);

        if (match != null)
        {
            match.CheckEnd();
        }
    }

    private void ResetPlayerAim(TeamMember member)
    {
        PlayerBall playerBall = member.ball as PlayerBall;

        if (playerBall == null || UIManager.Instance == null)
        {
            return;
        }

        try
        {
            playerBall.OnCancelLaunch();
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("TeamManager: could not reset the player's aim state: " + exception.Message);
        }
    }

    public void ReportEscaped(TeamMember member)
    {
        gutterEscapes++;
    }

    public void ReportFriendlyBump(TeamMember a, TeamMember b)
    {
        friendlyBumps++;
    }

    public void AwardGutterKnock()
    {
        bonusPoints += gutterKnockBonus;
        enemyGutterKnocks++;
    }

    private IEnumerator Respawn(TeamMember member)
    {
        AudioManager.Instance.spawnSound.Play();

        float waited = 0f;

        while (waited < respawnDelay)
        {
            if (UIManager.Instance == null || !UIManager.Instance.isPaused)
            {
                waited += Time.unscaledDeltaTime;
            }

            yield return null;
        }

        if (match != null && !match.matchRunning)
        {
            pendingRespawns--;
            respawning.Remove(member);
            yield break;
        }

        Ball ball = member.ball;

        ball.isEliminated = false;
        ball.canLaunch = true;
        member.ball.inDeadzone = false;
        member.harassTarget = null;
        member.assignedPickup = null;

        PlaceAtSpawn(member, members.IndexOf(member));
        ball.gameObject.SetActive(true);
        Debug.Log("[" + Time.time.ToString("F1") + "s] TeamManager " + teamId + ": " + member.name + " respawned at " + member.transform.position);

        if (ball.GetType().Name == "TwinBall")
        {
            ball.CancelInvoke();
            ball.SendMessage("Start", SendMessageOptions.DontRequireReceiver);
        }

        respawning.Remove(member);
        pendingRespawns--;
    }

    private void PlaceAtSpawn(TeamMember member, int index)
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("TeamManager " + teamId + ": no spawn points assigned, " + member.name + " was not moved");
            return;
        }

        Transform spawn = spawnPoints[index % spawnPoints.Length];

        if (spawn == null)
        {
            Debug.LogWarning("TeamManager " + teamId + ": a spawn point slot is empty, " + member.name + " was not moved");
            return;
        }

        member.transform.position = spawn.position;
        Debug.Log("TeamManager " + teamId + ": placed " + member.name + " at " + spawn.name + " " + spawn.position);

        Ball ball = member.ball != null ? member.ball : member.GetComponent<Ball>();

        if (ball != null && ball.rb != null)
        {
            ball.rb.linearVelocity = Vector3.zero;
            ball.rb.angularVelocity = Vector3.zero;
        }
    }

    private void ResolvePickup(AgentReport report)
    {
        TeamMember member = report.member;
        Transform pickup = report.chosenPickup;

        if (pickup == null)
        {
            if (member.assignedPickup != null && Time.time < member.assignedUntil)
            {
                claims[member] = member.assignedPickup;
            }
            else
            {
                claims.Remove(member);
            }

            return;
        }

        TeamMember holder = null;

        foreach (KeyValuePair<TeamMember, Transform> claim in claims)
        {
            if (claim.Key != member && claim.Value == pickup)
            {
                holder = claim.Key;
                break;
            }
        }

        if (holder == null)
        {
            claims[member] = pickup;
            return;
        }

        TeamMember loser;

        if (PickupScore(member, pickup) > PickupScore(holder, pickup))
        {
            claims.Remove(holder);
            claims[member] = pickup;
            loser = holder;
        }
        else
        {
            loser = member;
        }

        if (redirectLosers && !loser.ball.isPlayer)
        {
            Transform alternative = FindUnclaimedPickup(loser);

            if (alternative != null)
            {
                loser.assignedPickup = alternative;
                loser.assignedUntil = Time.time + assignDuration;
                claims[loser] = alternative;
            }
        }
    }

    private Transform FindUnclaimedPickup(TeamMember member)
    {
        Transform best = null;
        float bestDistance = float.MaxValue;

        foreach (Transform pickup in Pickups)
        {
            if (pickup == null || !pickup.gameObject.activeInHierarchy || claims.ContainsValue(pickup))
            {
                continue;
            }

            float distance = FlatDistance(member.transform.position, pickup.position);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = pickup;
            }
        }

        return best;
    }

    private float PickupScore(TeamMember member, Transform pickup)
    {
        float distance = FlatDistance(member.transform.position, pickup.position);
        float score = 1f / (1f + distance);

        if (!InEndgameAndTrailing() && member.ball.canAbility)
        {
            score *= 0.5f;
        }

        return score;
    }

    private float PickupValue(Transform pickup)
    {
        Point pad = pickup.GetComponent<Point>();
        return pad != null ? pad.amount : 1f;
    }

    private bool InEndgameAndTrailing()
    {
        if (match == null || opponent == null)
        {
            return false;
        }

        return match.TimeRemaining <= endgameWindow && Score <= opponent.Score;
    }

    private void AssignEndgamePickup()
    {
        if (!InEndgameAndTrailing() || Time.time < nextEndgameAssign)
        {
            return;
        }

        nextEndgameAssign = Time.time + endgameAssignCooldown;

        TeamMember bestMember = null;
        Transform bestPickup = null;
        float bestScore = 0f;

        foreach (TeamMember member in members)
        {
            if (member == null || member.ball.isPlayer || !member.IsActive)
            {
                continue;
            }

            foreach (Transform pickup in Pickups)
            {
                if (pickup == null || !pickup.gameObject.activeInHierarchy || claims.ContainsValue(pickup))
                {
                    continue;
                }

                float score = PickupValue(pickup) / (1f + FlatDistance(member.transform.position, pickup.position));

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMember = member;
                    bestPickup = pickup;
                }
            }
        }

        if (bestMember != null)
        {
            bestMember.assignedPickup = bestPickup;
            bestMember.assignedUntil = Time.time + assignDuration;
            claims[bestMember] = bestPickup;
        }
    }

    private List<TeamMember> GetGutterEnemies()
    {
        List<TeamMember> result = new List<TeamMember>();

        if (opponent == null)
        {
            return result;
        }

        foreach (TeamMember enemy in opponent.members)
        {
            if (enemy != null && enemy.IsActive && enemy.ball.inDeadzone)
            {
                result.Add(enemy);
            }
        }

        return result;
    }

    private void RunGutterAuctions()
    {
        foreach (TeamMember enemy in GetGutterEnemies())
        {
            float until;

            if (auctionedUntil.TryGetValue(enemy, out until) && Time.time < until)
            {
                continue;
            }

            auctionedUntil[enemy] = Time.time + auctionCooldown;

            TeamMember winner = null;
            float bestBid = 0f;

            foreach (TeamMember member in members)
            {
                if (member == null || member.ball.isPlayer || !member.WillingToAttackNearGutter())
                {
                    continue;
                }

                float bid = 1f / (1f + FlatDistance(member.transform.position, enemy.transform.position));

                if (member.ball.canAbility)
                {
                    bid *= 1.25f;
                }

                if (bid > bestBid)
                {
                    bestBid = bid;
                    winner = member;
                }
            }

            if (winner != null)
            {
                winner.harassTarget = enemy;
                winner.harassUntil = Time.time + harassDuration;
            }
        }
    }

    private TeamUpdate BuildUpdate(TeamMember member)
    {
        TeamUpdate result = new TeamUpdate();

        foreach (TeamMember other in members)
        {
            if (other != null && other != member && other.IsActive)
            {
                result.teammates.Add(other);
            }
        }

        result.gutterEnemies = GetGutterEnemies();

        foreach (KeyValuePair<TeamMember, Transform> claim in claims)
        {
            if (claim.Key != member)
            {
                result.claims[claim.Key] = claim.Value;
            }
        }

        result.teamPoints = Score;
        result.timeRemaining = match != null ? match.TimeRemaining : 0f;
        result.focusOnPoints = InEndgameAndTrailing();

        return result;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        Vector3 offset = a - b;
        offset.y = 0f;
        return offset.magnitude;
    }
}