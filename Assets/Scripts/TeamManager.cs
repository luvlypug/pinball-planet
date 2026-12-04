using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AgentReport
{
    public TeamMember member;
    public Vector3 position;
    public bool canAbility;
    public Transform chosenPickup;
    public bool willingToAttack;
    public bool inDeadzone;
}

public class TeamUpdate
{
    public List<TeamMember> teammates = new List<TeamMember>();
    public List<TeamMember> gutterEnemies = new List<TeamMember>();
    public Dictionary<TeamMember, Transform> claims = new Dictionary<TeamMember, Transform>();
    public int teamPoints;
    public float timeRemaining;
    public bool focusOnPoints;

    public bool IsClaimed(Transform pickup)
    {
        return claims.ContainsValue(pickup);
    }
}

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
            if (pendingRespawns > 0)
            {
                return true;
            }

            foreach (TeamMember member in members)
            {
                if (member != null && member.IsActive)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public void Setup(MatchManager matchManager, TeamManager opposingTeam)
    {
        match = matchManager;
        opponent = opposingTeam;
        members.Clear();
        claims.Clear();
        respawnsLeft.Clear();
        auctionedUntil.Clear();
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
            StartCoroutine(Respawn(member));
        }

        if (match != null)
        {
            match.CheckEnd();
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
        yield return new WaitForSeconds(respawnDelay);

        if (match != null && !match.matchRunning)
        {
            pendingRespawns--;
            yield break;
        }

        Ball ball = member.ball;

        ball.isEliminated = false;
        ball.canLaunch = true;
        member.inDeadzone = false;
        member.harassTarget = null;
        member.assignedPickup = null;

        PlaceAtSpawn(member, members.IndexOf(member));
        ball.gameObject.SetActive(true);

        if (ball.GetType().Name == "TwinBall")
        {
            ball.CancelInvoke();
            ball.SendMessage("Start", SendMessageOptions.DontRequireReceiver);
        }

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

        if (redirectLosers && !loser.isPlayer)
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
            if (member == null || member.isPlayer || !member.IsActive)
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
            if (enemy != null && enemy.IsActive && enemy.inDeadzone)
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
                if (member == null || member.isPlayer || !member.WillingToAttackNearGutter())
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