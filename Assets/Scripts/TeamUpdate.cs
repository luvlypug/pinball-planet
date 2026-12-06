using System.Collections.Generic;
using UnityEngine;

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