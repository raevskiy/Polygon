using KopliSoft.Inventory;
using UnityEngine;

namespace KopliSoft.Interaction
{
    public class StorageItemCreation : MonoBehaviour
    {
        public void Create(int itemId, int itemAmount)
        {
            StorageInventory destinationStorage = KopliSoft.Game.PlayerCharacter.Current.GetComponentInChildren<StorageInventory>();
            destinationStorage.AddItemToStorage(itemId, itemAmount);
        }

        public void Convert(int sourceItemId, int targetItemId)
        {
            StorageInventory destinationStorage = KopliSoft.Game.PlayerCharacter.Current.GetComponentInChildren<StorageInventory>();
            destinationStorage.RemoveItemFromStorage(sourceItemId, 1);
            destinationStorage.AddItemToStorage(targetItemId, 1);
        }
    }
}
