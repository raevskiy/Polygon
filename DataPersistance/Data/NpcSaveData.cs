using UnityEngine;

/// <summary>
/// Saved state of an NPC with a PatrolController: where it stands and which plan it follows.
/// </summary>
[System.Serializable]
public class NpcSaveData
{
    public Vector3 position;
    public Quaternion rotation;
    // "A".."H" (plan A..H), "Wait" (WaitAtPlace, at waitPosition), "Waypoint:/path" (GoToWaypoint), "" (the scene's own).
    public string plan;
    public Vector3 waitPosition;
}
