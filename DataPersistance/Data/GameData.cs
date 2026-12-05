using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class GameData
{
    public Vector3 playerPosition;
    public Quaternion playerRotation;

    public Vector3 airshipPosition;
    public Quaternion airshipRotation;

    public Dictionary<string, StorageItemData[]> storageItems;

    public float timeOfDay;
    public int daysCounter;

    // Notes, conclusions and tasks of the current chapter.
    public KopliSoft.Investigation.CaseFileState investigation;
    // Ink story state (visit counts, variables) as ink's own JSON.
    public string inkState;
    // The airship (KopliSoft.Vehicles.AirshipState).
    public AirshipSaveData airship;
    // Characters' weapons, ammo and health (KopliSoft.Game.CharacterState), by CharacterState id.
    public Dictionary<string, CharacterSaveData> characters;
    // NPCs' positions and patrol plans (KopliSoft.Behaviour.PatrolController), by hierarchy path.
    public Dictionary<string, NpcSaveData> npcs;

    public GameData()
    {
        playerPosition = new Vector3(870.689f, 63.777f, 819.854f);
        playerRotation = Quaternion.Euler(0, -163.377f, 0);

        airshipPosition = new Vector3(878.299988f, 75.5f, 840f);
        airshipRotation = Quaternion.Euler(0, 200f, 0);

        storageItems = new Dictionary<string, StorageItemData[]>();
        characters = new Dictionary<string, CharacterSaveData>();
        npcs = new Dictionary<string, NpcSaveData>();

        timeOfDay = 18;
        // The chapter's first day, as the day of the month.
        daysCounter = 4;
    }
}
