using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using DV.CabControls;
using DV.ThingTypes;
using HarmonyLib;
using UnityEngine;

namespace DVPaycheck
{
    internal sealed class PaperItem : MonoBehaviour
    {
        private static readonly AccessTools.FieldRef<ItemBase, Vector3?> originalLocalScale =
            AccessTools.FieldRefAccess<ItemBase, Vector3?>("originalLocalScale");
        private static GameObject prefab;
        private Texture[] pages;

        internal static bool PrefabAvailable
        {
            get
            {
                if (!prefab)
                    prefab = Resources.Load<GameObject>("ReceiptBooklet");
                return prefab && prefab.GetComponent<PageBook>() && prefab.GetComponent<DV.CabControls.Spec.Item>();
            }
        }

        internal static PaperItem CreateReceipt(string name, Texture[] pages, Vector3 position,
            Quaternion rotation, Transform parent, float scale) =>
            Create(name, pages, position, rotation, parent, paycheck: false, scale: scale);

        internal static PaperItem CreatePaycheck(string name, Texture[] pages, Vector3 position,
            Quaternion rotation, Transform parent) =>
            Create(name, pages, position, rotation, parent, paycheck: true, scale: 1f);

        private static PaperItem Create(string name, Texture[] pages, Vector3 position,
            Quaternion rotation, Transform parent, bool paycheck, float scale)
        {
            GameObject item = null;
            try
            {
                if (!PrefabAvailable)
                    throw new InvalidOperationException("The game receipt prefab is unavailable.");
                item = Instantiate(prefab, position, rotation, parent);
                if (!paycheck)
                {
                    // The receipt lies in the local X/Z plane. Halve its width only.
                    item.transform.localScale = Vector3.Scale(item.transform.localScale,
                        new Vector3(scale * 0.5f, scale, scale));
                    // Awake may have already cached the prefab scale that the game restores on pickup.
                    if (item.TryGetComponent(out ItemBase control))
                        originalLocalScale(control) = item.transform.localScale;
                    if (item.TryGetComponent(out CustomNonVrGrabAnchor anchor))
                        anchor.customLocalPosition += new Vector3(-0.03f, 0f, 0.08f);
                }
                item.name = name;
                var marker = item.AddComponent<PaperItem>();
                marker.pages = pages;
                if (paycheck)
                    item.AddComponent<PaycheckMoney>().Paper = marker;
                item.GetComponent<InventoryItemSpec>().NameOverride = name;
                var book = item.GetComponent<PageBook>();
                book.generateOnStart = false;
                book.pageTextures = pages;
                book.Generate();
                if (!book.PagesGenerated)
                    throw new InvalidOperationException("Could not generate the paper item.");
                return marker;
            }
            catch
            {
                if (item)
                    Destroy(item);
                foreach (Texture page in pages)
                    if (page)
                        Destroy(page);
                throw;
            }
        }

        private void OnDestroy()
        {
            if (pages != null)
                foreach (Texture page in pages)
                    if (page)
                        Destroy(page);
        }

        // Custom paper textures are transient. The save stores the ledger and
        // reconstructs its outstanding check at Home when the player returns.
        [HarmonyPatch(typeof(StorageSerializer), nameof(StorageSerializer.SaveStorage))]
        private static class StoragePatch
        {
            private static StorageType StorageMask(ItemBase item)
            {
                return item.GetComponent<PaperItem>()
                    ? (StorageType)(-1)
                    : item.SpecItem.excludeFromStorageSerialization;
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> input)
            {
                var field = AccessTools.Field(typeof(DV.CabControls.Spec.Item), "excludeFromStorageSerialization");
                var getter = AccessTools.PropertyGetter(typeof(ItemBase), nameof(ItemBase.SpecItem));
                var code = input.ToList();
                int index = code.FindIndex(i => i.LoadsField(field));
                if (index < 1 || !code[index - 1].Calls(getter))
                    throw new InvalidOperationException("The item save filter has an unexpected implementation.");
                code[index - 1].opcode = OpCodes.Call;
                code[index - 1].operand = AccessTools.Method(typeof(StoragePatch), nameof(StorageMask));
                code[index].opcode = OpCodes.Nop;
                code[index].operand = null;
                return code;
            }
        }
    }
}
