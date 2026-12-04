using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class MatchManager : MonoBehaviour
{
    public PlayerBall player;
    public List<Ball> aiBalls = new List<Ball>();
    public TeamManager teamA;
    public TeamManager teamB;
    public int aiOnPlayerTeam = 2;
    public float matchLength = 180f;
    public float adoptInterval = 0.5f;
    public float adoptMaxDistance = 4f;
    public bool startOnSceneLoad = true;
    public bool showResultScreens = true;
    public UnityEvent onMatchEnded;

    public bool matchRunning;
    public float TimeRemaining;
    public TeamManager winner;

    private float adoptTimer;

    void Start()
    {
        if (startOnSceneLoad)
        {
            StartMatch();
        }
        else
        {
            Debug.Log("MatchManager: startOnSceneLoad is off, call StartMatch() to begin");
        }
    }

    public void StartMatch()
    {
        if (teamA == null || teamB == null)
        {
            Debug.LogError("MatchManager: Team A or Team B is not assigned");
            return;
        }

        BallSpawner spawner = FindFirstObjectByType<BallSpawner>();

        if (spawner != null && spawner.enabled)
        {
            Debug.LogWarning("MatchManager: BallSpawner is enabled and will move balls away from the team spawn points");
        }

        TeamManager.Pickups.Clear();

        foreach (GameObject pickup in GameObject.FindGameObjectsWithTag("Point"))
        {
            Point pad = pickup.GetComponent<Point>();

            if (pad != null && pad.amount > 0)
            {
                TeamManager.Pickups.Add(pickup.transform);
            }
        }

        teamA.Setup(this, teamB);
        teamB.Setup(this, teamA);

        List<Ball> pool = new List<Ball>(aiBalls);
        Shuffle(pool);

        teamA.Register(player);

        for (int i = 0; i < pool.Count; i++)
        {
            if (i < aiOnPlayerTeam)
            {
                teamA.Register(pool[i]);
            }
            else
            {
                teamB.Register(pool[i]);
            }
        }

        winner = null;
        TimeRemaining = matchLength;
        adoptTimer = 0f;
        matchRunning = true;

        ActivateAll();
    }

    void ActivateAll()
    {
        foreach (TeamMember member in AllMembers())
        {
            if (member != null && !member.gameObject.activeSelf)
            {
                member.gameObject.SetActive(true);
            }
        }
    }

    void Update()
    {
        if (!matchRunning)
        {
            return;
        }

        adoptTimer += Time.deltaTime;

        if (adoptTimer >= adoptInterval)
        {
            adoptTimer = 0f;
            AdoptUnknownBalls();
        }

        TimeRemaining -= Time.deltaTime;

        if (TimeRemaining <= 0f)
        {
            TimeRemaining = 0f;

            if (teamA.Score > teamB.Score)
            {
                EndMatch(teamA);
            }
            else if (teamB.Score > teamA.Score)
            {
                EndMatch(teamB);
            }
            else
            {
                EndMatch(null);
            }
        }
    }

    public void CheckEnd()
    {
        if (!matchRunning)
        {
            return;
        }

        if (!teamA.HasBallsLeft)
        {
            EndMatch(teamB);
        }
        else if (!teamB.HasBallsLeft)
        {
            EndMatch(teamA);
        }
    }

    void AdoptUnknownBalls()
    {
        foreach (Ball ball in FindObjectsByType<Ball>(FindObjectsSortMode.None))
        {
            if (ball.GetComponent<TeamMember>() != null)
            {
                continue;
            }

            TeamMember member = ball.gameObject.AddComponent<TeamMember>();
            member.isTemporary = true;

            TeamMember parent = NearestRegistered(ball.transform.position);

            if (parent != null)
            {
                member.team = parent.team;
                member.teamId = parent.teamId;
            }
        }
    }

    TeamMember NearestRegistered(Vector3 position)
    {
        TeamMember best = null;
        float bestDistance = adoptMaxDistance;

        foreach (TeamMember member in AllMembers())
        {
            if (member == null || !member.IsActive)
            {
                continue;
            }

            float distance = Vector3.Distance(member.transform.position, position);

            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = member;
            }
        }

        return best;
    }

    List<TeamMember> AllMembers()
    {
        List<TeamMember> all = new List<TeamMember>(teamA.members);
        all.AddRange(teamB.members);
        return all;
    }

    void EndMatch(TeamManager winningTeam)
    {
        matchRunning = false;
        winner = winningTeam;

        string result = winningTeam == null ? "Draw" : "Team " + winningTeam.teamId + " wins";
        Debug.Log("Match over: " + result + " | A " + teamA.Score + " B " + teamB.Score);

        if (showResultScreens && UIManager.Instance != null)
        {
            TeamMember playerMember = player != null ? player.GetComponent<TeamMember>() : null;
            bool playerWon = winningTeam != null && playerMember != null && playerMember.team == winningTeam;
            GameObject screen = playerWon ? UIManager.Instance.winScreen : UIManager.Instance.loseScreen;

            if (screen != null)
            {
                screen.SetActive(true);
            }

            UIManager.Instance.Pause();
        }

        if (onMatchEnded != null)
        {
            onMatchEnded.Invoke();
        }
    }

    void Shuffle(List<Ball> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Ball temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}