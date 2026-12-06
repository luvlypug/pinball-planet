using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MatchHUD : MonoBehaviour
{
    [SerializeField] private Image scoreBar;
    [SerializeField] private Image teamAScoreBar;
    [SerializeField] private Image teamBScoreBar;
    [SerializeField] private TextMeshProUGUI teamAPointsText;
    [SerializeField] private TextMeshProUGUI teamBPointsText;

    public MatchManager match;
    public bool showDetails = true;
    public float panelWidth = 400f;

    private GUIStyle labelStyle;
    private GUIStyle panelStyle;
    private GUIStyle timerStyle;
    private int builtForHeight = -1;

    void Start()
    {
        float scoreBarWidth = scoreBar.rectTransform.rect.width - 20;

        teamAScoreBar.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, scoreBarWidth / 2 + 10);
        teamBScoreBar.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, scoreBarWidth / 2 - 10);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
        {
            showDetails = !showDetails;
        }

        float scoreBarWidth = scoreBar.rectTransform.rect.width - 20;
        float totalScore = match.teamA.Score + match.teamB.Score;

        if (totalScore > 0)
        {
            teamAScoreBar.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, match.teamA.Score / totalScore * scoreBarWidth + 10);
            teamBScoreBar.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, match.teamB.Score / totalScore * scoreBarWidth - 10);
        }
        else
        {
            teamAScoreBar.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, scoreBarWidth / 2 + 10);
            teamBScoreBar.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, scoreBarWidth / 2 - 10);
        }

        teamAPointsText.text = "Team Venus " + match.teamA.Score.ToString();
        teamBPointsText.text = match.teamB.Score.ToString() + " Team Mars";
    }

    void OnGUI()
    {
        if (match == null || match.teamA == null || match.teamB == null)
        {
            return;
        }

        BuildStyles();
        DrawTimer();

        float lineHeight = labelStyle.fontSize * 1.7f;
        float y = 35f;

        y += DrawGroup(new Vector2(10f, y), match.teamA, lineHeight) + 10f;
        DrawGroup(new Vector2(10f, y), match.teamB, lineHeight);
    }

    void DrawTimer()
    {
        string text;
        float width;

        if (match.matchOver)
        {
            text = "MATCH OVER: " + match.resultText.ToUpper();
            width = 460f;
        }
        else
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, match.TimeRemaining));
            text = string.Format("{0}:{1:00}", seconds / 60, seconds % 60);
            width = 160f;
        }

        GUI.Label(new Rect(Screen.width / 2f - width / 2f, 10f, width, timerStyle.fontSize * 1.8f), text, timerStyle);
    }

    float DrawGroup(Vector2 position, TeamManager group, float lineHeight)
    {
        int lines = 3 + (showDetails ? group.members.Count : 0);
        float height = lines * lineHeight + 40f;

        if (showDetails)
        {
            GUILayout.BeginArea(new Rect(position.x, position.y, panelWidth, height), panelStyle);

            string title = group.displayName;

            if (ContainsPlayer(group))
            {
                title += " (you)";
            }

            string hex = ColorUtility.ToHtmlStringRGB(group.teamColor);
            GUILayout.Label("<b><color=#" + hex + ">" + title + "</color></b>", labelStyle);
            GUILayout.Label("Score " + group.Score + "   Knocked out " + group.enemyGutterKnocks + "   Lost " + group.friendlyGutterLosses, labelStyle);
            GUILayout.Label("Friendly bumps " + group.friendlyBumps + "   Gutter escapes " + group.gutterEscapes, labelStyle);

            foreach (TeamMember member in group.members)
            {
                GUILayout.Label(MemberLine(group, member), labelStyle);
            }

            GUILayout.EndArea();
        }


        return height;
    }

    bool ContainsPlayer(TeamManager group)
    {
        foreach (TeamMember member in group.members)
        {
            if (member != null && member.ball.isPlayer)
            {
                return true;
            }
        }

        return false;
    }

    string MemberLine(TeamManager group, TeamMember member)
    {
        if (member == null)
        {
            return "  missing";
        }

        string label = member.ball.isPlayer ? "Player" : member.name;
        string state;

        if (member.ball == null)
        {
            state = "waiting";
        }
        else if (!member.ball.isEliminated)
        {
            state = "active";
        }
        else if (group.IsRespawning(member))
        {
            state = "respawning";
        }
        else
        {
            state = "out";
        }

        return "  " + label + "   pts " + member.totalPointsEarned + "   " + state + "   lives " + group.RespawnsLeft(member);
    }

    void BuildStyles()
    {
        if (labelStyle != null && builtForHeight == Screen.height)
        {
            return;
        }

        builtForHeight = Screen.height;
        int size = Mathf.Max(12, Mathf.RoundToInt(Screen.height * 0.022f));

        Texture2D background = new Texture2D(1, 1);
        background.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.6f));
        background.Apply();

        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = size;
        labelStyle.richText = true;
        labelStyle.normal.textColor = Color.white;
        labelStyle.wordWrap = false;

        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = background;
        panelStyle.padding = new RectOffset(10, 10, 8, 8);

        timerStyle = new GUIStyle(GUI.skin.label);
        timerStyle.fontSize = Mathf.RoundToInt(size * 1.5f);
        timerStyle.fontStyle = FontStyle.Bold;
        timerStyle.alignment = TextAnchor.MiddleCenter;
        timerStyle.normal.textColor = Color.white;
        timerStyle.normal.background = background;
    }
}