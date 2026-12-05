using System.Collections.Generic;
using Opsive.ThirdPersonController;
using UnityEngine;

namespace KopliSoft.Game
{
    /// <summary>
    /// Saves what a character carries in Opsive's inventory (weapons and their loaded and spare ammo, secondary items such
    /// as grenades), the weapon in hand, and Opsive health and shield. Put it on any character with Opsive's Inventory
    /// and/or Health (Anna, NPCs whose weapons or wounds matter). Each one is saved
    /// under its id. Anna's position is saved by SceneController; the InventoryMaster bag by StorageInventory.
    /// A character saved dead is not restored: it comes back with the scene's health (dying needs Opsive's death flow).
    /// Opsive loads the default loadout in its Start; loading happens later (ChapterStart), so the saved counts replace it.
    /// </summary>
    public class CharacterState : MonoBehaviour, IDataPersistence
    {
        [Tooltip("The key of this character in the save game; must be unique. Empty: the GameObject name")]
        [SerializeField] private string id;

        // Where Opsive's ItemType assets live (Resources/ItemTypes), to find an item by its saved name.
        private const string ItemTypesFolder = "ItemTypes";

        private Opsive.ThirdPersonController.Inventory inventory;
        private Health health;

        public string Id { get { return string.IsNullOrEmpty(id) ? gameObject.name : id; } }

        void Awake()
        {
            inventory = GetComponent<Opsive.ThirdPersonController.Inventory>();
            health = GetComponent<Health>();
        }

        public void SaveData(ref GameData data)
        {
            var saved = new CharacterSaveData();
            if (inventory != null)
            {
                var available = new List<ItemType>();
                inventory.GetAvailableItems(ref available);
                foreach (var itemType in available)
                {
                    if (itemType is PrimaryItemType)
                    {
                        saved.items.Add(new CharacterItemData
                        {
                            itemType = itemType.name,
                            loaded = inventory.GetItemCount(itemType, true),
                            unloaded = inventory.GetItemCount(itemType, false)
                        });
                    }
                    else
                    {
                        saved.items.Add(new CharacterItemData { itemType = itemType.name, loaded = inventory.GetItemCount(itemType) });
                    }
                }
                var current = inventory.GetCurrentItem(typeof(PrimaryItemType));
                saved.equipped = current != null && current.ItemType != null ? current.ItemType.name : "";
            }
            if (health != null)
            {
                saved.health = health.CurrentHealth;
                saved.shield = health.CurrentShield;
            }
            if (data.characters == null)
            {
                data.characters = new Dictionary<string, CharacterSaveData>();
            }
            data.characters[Id] = saved;
        }

        public void LoadData(GameData data)
        {
            CharacterSaveData saved;
            if (data.characters == null || !data.characters.TryGetValue(Id, out saved) || saved == null)
            {
                // Not in this save (an older save, or a character added since): keep the scene's loadout and health.
                return;
            }
            if (inventory != null)
            {
                RestoreItems(saved);
            }
            if (health != null && saved.health > 0)
            {
                health.SetHealthAmount(saved.health);
                health.SetShieldAmount(saved.shield);
            }
        }

        private void RestoreItems(CharacterSaveData saved)
        {
            var known = new Dictionary<string, ItemType>();
            foreach (var itemType in Resources.LoadAll<ItemType>(ItemTypesFolder))
            {
                known[itemType.name] = itemType;
            }

            foreach (var item in saved.items)
            {
                ItemType itemType;
                if (string.IsNullOrEmpty(item.itemType) || !known.TryGetValue(item.itemType, out itemType))
                {
                    Debug.LogWarning("CharacterState (" + Id + "): no item type '" + item.itemType + "' in Resources/" + ItemTypesFolder + ", not restored", this);
                    continue;
                }
                // Items picked up after the start of the game are not in the default loadout.
                if (!inventory.HasItem(itemType))
                {
                    inventory.PickupItem(itemType.ID, 1, false, true);
                }
                if (itemType is PrimaryItemType)
                {
                    inventory.SetItemCount(itemType, item.loaded, item.unloaded);
                }
                else
                {
                    inventory.SetItemCount(itemType, item.loaded, -1);
                }
            }

            ItemType equipped;
            var current = inventory.GetCurrentItem(typeof(PrimaryItemType));
            if (!string.IsNullOrEmpty(saved.equipped) && known.TryGetValue(saved.equipped, out equipped)
                && equipped is PrimaryItemType && (current == null || current.ItemType != equipped))
            {
                inventory.EquipItem((PrimaryItemType)equipped);
            }
        }
    }
}
