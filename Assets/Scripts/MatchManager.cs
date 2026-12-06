using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class MatchManager : MonoBehaviour
{
    [SerializeField] private List<Material> teamOutlineMaterials;
    [SerializeField][ColorUsage(true)] private List<Color> teamColors;
    [SerializeField] private TextMeshProUGUI TimerText;

    public PlayerBall player;
    public List<Ball> aiBalls = new List<Ball>();
    public TeamManager teamA;
    public TeamManager teamB;
    public int aiOnPlayerTeam = 2;
    public float matchLength = 90f;
    public float adoptInterval = 0.5f;
    public float adoptMaxDistance = 4f;
    public bool startOnSceneLoad = true;
    public bool showResultScreens = true;
    public UnityEvent onMatchEnded;

    public bool matchRunning;
    public bool matchOver;
    public float TimeRemaining;
    public TeamManager winner;
    public string resultText = "";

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

    void Update()
    {
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, TimeRemaining));
        TimerText.text = string.Format("{0}:{1:00}", seconds / 60, seconds % 60);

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
                EndMatch(teamA, "time ran out");
            }
            else if (teamB.Score > teamA.Score)
            {
                EndMatch(teamB, "time ran out");
            }
            else
            {
                EndMatch(null, "time ran out with tied scores");
            }
        }
    }

    public void StartMatch()
    {
        if (teamA == null || teamB == null)
        {
            Debug.LogError("MatchManager: Team A or Team B is not assigned");
            return;
        }

        if (GameplayManager.Instance != null && GameplayManager.Instance.currentMode != GameplayManager.GameMode.Team)
        {
            Debug.LogWarning("MatchManager: GameplayManager.currentMode is not Team in this scene, so the free-for-all BallSpawner logic may interfere");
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

        teamA.displayName = "Team Venus";
        teamB.displayName = "Team Mars";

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
                pool[i].outlineRenderer.material = teamOutlineMaterials[0];
                pool[i].face.GetComponent<SpriteRenderer>().color = teamColors[0];
            }
            else
            {
                teamB.Register(pool[i]);
                pool[i].outlineRenderer.material = teamOutlineMaterials[1];
                pool[i].face.GetComponent<SpriteRenderer>().color = teamColors[1];
            }
        }

        if (teamA.members.Count == 0 || teamB.members.Count == 0)
        {
            Debug.LogWarning("MatchManager: a team has no balls (Team A " + teamA.members.Count + ", Team B " + teamB.members.Count + "). Check the Player slot, the Ai Balls list, and aiOnPlayerTeam");
        }

        winner = null;
        resultText = "";
        TimeRemaining = matchLength;
        adoptTimer = 0f;
        matchOver = false;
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

    public void CheckEnd()
    {
        if (!matchRunning)
        {
            return;
        }

        if (!teamA.HasBallsLeft)
        {
            EndMatch(teamB, "Team A has no balls or respawns left");
        }
        else if (!teamB.HasBallsLeft)
        {
            EndMatch(teamA, "Team B has no balls or respawns left");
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

    void EndMatch(TeamManager winningTeam, string reason)
    {
        matchRunning = false;
        matchOver = true;
        winner = winningTeam;
        resultText = winningTeam == null ? "Draw" : winningTeam.displayName + " wins";

        Debug.Log("Match over (" + reason + "): " + resultText + " | A " + teamA.Score + " B " + teamB.Score);

        if (showResultScreens && UIManager.Instance != null)
        {
            TeamMember playerMember = player != null ? player.GetComponent<TeamMember>() : null;
            //bool playerWon = winningTeam != null && playerMember != null && playerMember.team == winningTeam;
            //GameObject screen = playerWon ? UIManager.Instance.winScreen : UIManager.Instance.loseScreen;

            UIManager.Instance.endScreen.SetActive(true);
            UIManager.Instance.endText.text = resultText;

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