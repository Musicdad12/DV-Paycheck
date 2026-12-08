using System;
using DV.Common;
using DV.InventorySystem;
using DV.UserManagement;
using UnityEngine;

namespace DVPaycheck
{
    internal sealed class HomeCheck : MonoBehaviour
    {
        private const string TablePath = "OptimizableObjects/HouseItemStaticParent/PropsPlayerHouse01/KitchenTable";
        private static HomeCheck monitor;
        private static PaperItem check;
        private Transform table;
        private float nextSearch;
        private int printedOrderCount;
        private float retryAfter;
        private int lastInventorySlot = -1;
        private int lastHandSlot = -1;
        private bool lastStored;

        internal static void EnsureMonitor(JobValidator validator)
        {
            if (monitor)
                return;
            var root = new GameObject(Plugin.Name);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, validator.gameObject.scene);
            monitor = root.AddComponent<HomeCheck>();
        }

        internal static bool IsCurrent(PaperItem item) => check == item;

        internal bool ObserveInventory(Inventory inventory)
        {
            if (!check || !inventory)
                return false;

            GameObject item = check.gameObject;
            int inventorySlot = inventory.IndexOf(item);
            int handSlot = inventory.GetEquipSlotForItem(item);
            bool stored = inventory.Contains(item, false);
            if (inventorySlot != lastInventorySlot || handSlot != lastHandSlot || stored != lastStored)
            {
                lastInventorySlot = inventorySlot;
                lastHandSlot = handSlot;
                lastStored = stored;
                Plugin.Log("Paycheck inventory state: slot=" + inventorySlot
                    + ", hand=" + handSlot + ", stored=" + stored + ".");
            }

            if (stored && handSlot < 0 && check.TryGetComponent(out PaycheckMoney payable))
                return payable.Deposit(inventory);
            return false;
        }

        internal static void OnPaid(PaperItem item)
        {
            if (check == item)
                check = null;
        }

        internal static void Remove()
        {
            PaperItem old = check;
            check = null;
            if (old)
                Destroy(old.gameObject);
        }

        private void Update()
        {
            if (!Plugin.Enabled || LoadingScreenManager.IsLoading || !PlayerManager.PlayerTransform)
                return;
            try
            {
                if (Time.unscaledTime < nextSearch)
                    return;
                nextSearch = Time.unscaledTime + 0.5f;
                Ledger ledger = Plugin.CurrentLedger();
                if (ledger == null || ledger.Pending.Count == 0)
                    return;
                Inventory inventory = Inventory.Instance;
                if (ObserveInventory(inventory) || Time.unscaledTime < retryAfter)
                    return;
                if (!table)
                {
                    GameObject house = GameObject.Find("PlayerHouse01");
                    if (!house)
                        return;
                    table = house.transform.Find(TablePath);
                }
                if (!table || !table.gameObject.activeInHierarchy ||
                    (PlayerManager.PlayerTransform.position - table.position).sqrMagnitude > 18f * 18f)
                    return;

                if (check)
                {
                    var item = check.GetComponent<DV.CabControls.ItemBase>();
                    if (item.IsGrabbed() || (inventory && inventory.Contains(check.gameObject, false)))
                        return;
                    if (printedOrderCount == ledger.Pending.Count &&
                        (check.transform.position - table.position).sqrMagnitude < 9f)
                        return;
                    Remove();
                }

                if (!TryFindTabletop(out Vector3 position))
                    return;
                IUserProfile user = UserManager.Instance.CurrentUser;
                string payee = string.IsNullOrWhiteSpace(user?.Name) ? "Train Engineer" : user.Name.Trim();
                PlacePaycheck(ledger, payee, position);
            }
            catch (Exception error)
            {
                retryAfter = Time.unscaledTime + 10f;
                Plugin.Log(error);
            }
        }

        private void PlacePaycheck(Ledger ledger, string payee, Vector3 position)
        {
            check = PaperItem.CreatePaycheck(Plugin.Name, PaperArt.Check(ledger, payee),
                position, table.rotation * Quaternion.Euler(0f, 180f, 0f), table);
            printedOrderCount = ledger.Pending.Count;
            Plugin.Log("Placed paycheck for " + printedOrderCount + " order(s) at Home.");
        }

        private bool TryFindTabletop(out Vector3 position)
        {
            position = default(Vector3);
            BoxCollider top = null;
            float widest = 0f;
            foreach (BoxCollider candidate in table.GetComponentsInChildren<BoxCollider>())
            {
                Vector3 size = candidate.bounds.size;
                float area = size.x * size.z;
                if (candidate.enabled && !candidate.isTrigger && area > widest)
                {
                    top = candidate;
                    widest = area;
                }
            }
            if (!top)
                return false;
            Vector3 point = top.center;
            point.y += top.size.y / 2f;
            position = top.transform.TransformPoint(point) + table.forward * 0.12f + Vector3.up * 0.035f;
            return true;
        }

        private void OnDestroy()
        {
            if (monitor == this)
            {
                Remove();
                monitor = null;
            }
        }
    }
}
