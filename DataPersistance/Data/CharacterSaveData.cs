using System.Collections.Generic;

/// <summary>
/// Saved state of a character (see KopliSoft.Game.CharacterState): Opsive items with their counts, the item in hand,
/// health and shield. Items are stored by their ItemType asset name, e.g. "Revolver".
/// </summary>
[System.Serializable]
public class CharacterSaveData
{
    public List<CharacterItemData> items = new List<CharacterItemData>();
    // The primary item in hand; empty or the unequipped item type (e.g. "NoWeapon") when nothing is drawn.
    public string equipped;
    public float health;
    public float shield;
}

[System.Serializable]
public class CharacterItemData
{
    public string itemType;
    // Primary items (weapons): the loaded ammo and the spare ammo. Secondary items (e.g. grenades): the count, spare unused.
    public int loaded;
    public int unloaded;
}
