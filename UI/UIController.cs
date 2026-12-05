using Fungus;
using UnityEngine;
using KopliSoft.Inventory;
using KopliSoft.Interaction;
using KopliSoft.Dialogue;

namespace KopliSoft.UI
{
    public class UIController : MonoBehaviour
    {
        [SerializeField]
        private InventoryController inventoryConroller;

        private int guiCounter = 0;
        // Gameplay input of the player character is blocked while this is above 0 (UI open).
        private int inputCounter = 0;

        void Start()
        {
            BlockSignals.OnBlockStart += OnBlockStart;
            BlockSignals.OnBlockEnd += OnBlockEnd;
            Inventory.Inventory.InventoryOpen += InventoryOpened;
            Inventory.Inventory.InventoryClose += InventoryClosed;
            ShowPanels.PanelOpenedEvent += IncreaseAllCounters;
            ShowPanels.PanelClosedEvent += DecreaseAllCounters;
            ModalUI.Opened += OnModalOpened;
            ModalUI.Closed += OnModalClosed;
        }

        private void OnDestroy()
        {
            BlockSignals.OnBlockStart -= OnBlockStart;
            BlockSignals.OnBlockEnd -= OnBlockEnd;
            Inventory.Inventory.InventoryOpen -= InventoryOpened;
            Inventory.Inventory.InventoryClose -= InventoryClosed;
            ShowPanels.PanelOpenedEvent -= IncreaseAllCounters;
            ShowPanels.PanelClosedEvent -= DecreaseAllCounters;
            ModalUI.Opened -= OnModalOpened;
            ModalUI.Closed -= OnModalClosed;
        }

        // Ink dialogues and the notebook behave like a Fungus dialog block.
        private void OnModalOpened()
        {
            IncreaseAllCounters();
            inventoryConroller.BlockInventoryUI();
        }

        private void OnModalClosed()
        {
            DecreaseAllCounters();
            inventoryConroller.UnblockInventoryUI();
        }

        private void InventoryOpened()
        {
            IncreaseAllCounters();
        }

        private void InventoryClosed(Inventory.Inventory inv)
        {
            DecreaseAllCounters();
        }

        private void OnBlockStart(Block block)
        {
            if (block.BlockName.Equals("Start"))
            {
                IncreaseAllCounters();
                inventoryConroller.BlockInventoryUI();
            }
        }

        private void OnBlockEnd(Block block)
        {
            if (block.BlockName.Equals("End"))
            {
                DecreaseAllCounters();
                inventoryConroller.UnblockInventoryUI();
            }
        }

        private void IncreaseAllCounters()
        {
            guiCounter++;
            inputCounter++;
            OnCountersIncreased();
        }

        private void DecreaseAllCounters()
        {
            guiCounter--;
            inputCounter--;
            OnCountersDecreased();
        }

        private void OnCountersIncreased()
        {
            if (guiCounter == 1)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (inputCounter == 1)
            {
                Opsive.ThirdPersonController.EventHandler.ExecuteEvent(KopliSoft.Game.PlayerCharacter.Current, "OnAllowGameplayInput", false);
            }
        }

        private void OnCountersDecreased()
        {
            if (guiCounter == 0)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (inputCounter == 0)
            {
                Opsive.ThirdPersonController.EventHandler.ExecuteEvent(KopliSoft.Game.PlayerCharacter.Current, "OnAllowGameplayInput", true);
                Input.ResetInputAxes();
            }
        }
    }
}
