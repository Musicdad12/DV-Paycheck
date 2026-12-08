using UnityEngine;
using DV.InventorySystem;

namespace DVPaycheck
{
    internal sealed class PaycheckMoney : MonoBehaviour
    {
        internal PaperItem Paper { get; set; }

        private Ledger PayableLedger
        {
            get
            {
                if (!Plugin.Enabled || !Paper || !HomeCheck.IsCurrent(Paper))
                    return null;
                Ledger ledger = Plugin.CurrentLedger();
                return HomeCheck.IsCurrent(Paper) ? ledger : null;
            }
        }

        internal bool Deposit(Inventory inventory)
        {
            return DepositLedger(inventory, PayableLedger, Paper);
        }

        private static bool DepositLedger(Inventory inventory, Ledger ledger, PaperItem paper)
        {
            if (!inventory || ledger == null || ledger.Pending.Count == 0)
                return false;

            double total = ledger.Total;
            double balance = inventory.PlayerMoney;
            var orders = ledger.Pending.ToArray();
            ledger.Pending.Clear();
            try
            {
                if (total > 0 && !inventory.AddMoney(total))
                {
                    ledger.Pending.InsertRange(0, orders);
                    return false;
                }
            }
            catch (System.Exception error)
            {
                Plugin.Log(error);
                // An inventory listener can throw after the wallet was credited.
                if (inventory.PlayerMoney == balance)
                {
                    ledger.Pending.InsertRange(0, orders);
                    return false;
                }
            }

            HomeCheck.OnPaid(paper);
            Plugin.Log("Redeemed " + MoneyText.Format(total) + " for " + orders.Length + " order(s).");
            if (paper)
                RemovePaper(inventory, paper.gameObject);
            return true;
        }

        private static void RemovePaper(Inventory inventory, GameObject paper)
        {
            try
            {
                if (inventory.GetEquipSlotForItem(paper) >= 0)
                    inventory.DropItemFromHandsOrInventory(paper);
                if (!inventory.PurgeFromInventory(paper))
                {
                    int slot = inventory.IndexOf(paper);
                    if (slot >= 0)
                        inventory.DropItemFromHandsOrInventory(slot, true);
                }
            }
            catch (System.Exception error)
            {
                Plugin.Log(error);
            }
            finally
            {
                inventory.DestroyItem(paper);
            }
        }

    }
}
