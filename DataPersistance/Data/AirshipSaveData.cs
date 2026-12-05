/// <summary>
/// Saved state of the airship (see KopliSoft.Vehicles.AirshipState).
/// </summary>
[System.Serializable]
public class AirshipSaveData
{
    public bool moored;
    public bool captainInside = true;
    public bool landingComplete;
    // The landing animation has started (and has not completed yet: how far it got, 0..1), so a game saved during the
    // landing resumes it.
    public bool landingStarted;
    public float landingProgress;
    public bool talkingToCaptainUnlocked;
}
