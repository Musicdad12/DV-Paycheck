using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using DV.InventorySystem;
using DV.Logic.Job;
using DV.ThingTypes;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;

public static class StashProbe
{
    public static bool Load(UnityModManager.ModEntry mod)
    {
        var root = new GameObject("DV Paycheck stash test");
        try
        {
            const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
            const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var assembly = Assembly.LoadFrom(Path.Combine(mod.Path, "..", "DV Paycheck", "DV Paycheck.dll"));
            var save = SaveGameManager.Instance;
            save.data = new SaveGameData();
            object ledger = assembly.GetType("DVPaycheck.Plugin").GetMethod("CurrentLedger", Static).Invoke(null, null);
            var pending = (IList)ledger.GetType().GetField("Pending").GetValue(ledger);
            var type = assembly.GetType("DVPaycheck.OrderPay");
            var order = Activator.CreateInstance(type, true);
            type.GetField("Order").SetValue(order, "TEST-01");
            type.GetField("Total").SetValue(order, 125.25d);
            pending.Add(order);
            var inventory = root.AddComponent<ProbeInventory>();
            inventory.AddMoney(10);
            if (!ControlsInstantiatorBase.Instance)
                root.AddComponent<DV.CabControls.ControlsInstantiator>();
            var markerType = assembly.GetType("DVPaycheck.PaperItem");
            var moneyType = assembly.GetType("DVPaycheck.PaycheckMoney");
            var home = assembly.GetType("DVPaycheck.HomeCheck");
            var monitor = root.AddComponent(home);
            home.GetField("table", Instance).SetValue(monitor, root.transform);
            home.GetMethod("PlacePaycheck", Instance).Invoke(monitor,
                new object[] { ledger, "Train Engineer", Vector3.zero });
            var marker = (Component)home.GetField("check", Static).GetValue(null);
            var paper = marker.gameObject;
            var money = paper.GetComponent(moneyType);
            if (!money || !paper.GetComponent<PageBook>().PagesGenerated)
                throw new InvalidOperationException("Table paycheck lacks its payable marker or page.");
            inventory.EquipItem(paper, 0, 0);
            if (inventory.GetEquippedItemAtSlot(0) != paper || !inventory.Contains(paper, true) ||
                inventory.Contains(paper, false))
                throw new InvalidOperationException("Pickup did not reserve a hotbar slot.");
            if (inventory.PlayerMoney != 10 || pending.Count != 1)
                throw new InvalidOperationException("The check paid out before storing.");
            var observe = home.GetMethod("ObserveInventory", Instance);
            if ((bool)observe.Invoke(monitor, new object[] { inventory }) || inventory.PlayerMoney != 10)
                throw new InvalidOperationException("A held paycheck was incorrectly redeemed.");
            inventory.UnequipItem(true, 0);
            if (!inventory.Contains(paper, false) || inventory.PlayerMoney != 10)
                throw new InvalidOperationException("Paycheck did not go through the normal store operation.");
            if (!(bool)observe.Invoke(monitor, new object[] { inventory }))
                throw new InvalidOperationException("Inventory observation did not redeem the stored check.");
            if (inventory.PlayerMoney != 135.25 || inventory.Contains(paper, true) || pending.Count != 0 ||
                home.GetField("check", Static).GetValue(null) != null)
                throw new InvalidOperationException("Tab transaction failed. Wallet=" + inventory.PlayerMoney +
                    ", in inventory=" + inventory.Contains(paper, true));
            var deposit = moneyType.GetMethod("Deposit", Instance);
            if ((bool)deposit.Invoke(money, new object[] { inventory }))
                throw new InvalidOperationException("Redeemed paper was still payable.");
            if (inventory.PlayerMoney != 135.25)
                throw new InvalidOperationException("Second stash paid twice.");
            mod.Logger.Log("Tab transaction passed: wallet increased once and inventory slot cleared.");
            pending.Add(order);
            var receipt = (Component)markerType.GetMethod("CreateReceipt", Static).Invoke(null,
                new object[] { "Test receipt", new[] { new Texture2D(32, 32) },
                    Vector3.zero, Quaternion.identity, root.transform, 0.5f });
            var ordinaryItem = receipt.gameObject;
            if (ordinaryItem.GetComponent(moneyType))
                throw new InvalidOperationException("An order receipt was incorrectly marked payable.");
            inventory.EquipItem(ordinaryItem, 0, 0);
            inventory.UnequipItem(true, 0);
            observe.Invoke(monitor, new object[] { inventory });
            if (!inventory.Contains(ordinaryItem, false) || inventory.PlayerMoney != 135.25 ||
                pending.Count != 1)
                throw new InvalidOperationException("Ordinary item changed payroll.");
            mod.Logger.Log("Normal inventory item passed: stored without changing payroll.");
            TestCashOutlet(root, mod, pending, markerType, moneyType);
            return true;
        }
        catch (Exception error)
        {
            mod.Logger.Error(error.ToString());
            return false;
        }
        finally
        {
            UnityEngine.Object.Destroy(root);
        }
    }

    private static void TestCashOutlet(GameObject root, UnityModManager.ModEntry mod, IList pending,
        Type markerType, Type moneyType)
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var report = Harmony.GetPatchInfo(typeof(JobValidator).GetMethod(nameof(JobValidator.ValidateJob)));
        if (report != null && System.Linq.Enumerable.Contains(report.Owners, "DV Paycheck"))
            throw new InvalidOperationException("DV Paycheck still patches the original job report path.");

        var outlet = new GameObject("Validator cash outlet test");
        outlet.transform.SetParent(root.transform);
        outlet.SetActive(false);
        var printer = outlet.AddComponent<MoneyPrinterJobValidator>();
        var lamp = outlet.AddComponent<LampControl>();
        var indicator = outlet.AddComponent<IndicatorEmission>();
        typeof(LampControl).GetField("lampInd", Private).SetValue(lamp, indicator);
        var tone = new GameObject("Test layered audio");
        tone.transform.SetParent(outlet.transform);
        var alarm = tone.AddComponent<LayeredAudio>();
        var layers = AccessTools.Field(typeof(LayeredAudio), "layers");
        layers.SetValue(alarm, Array.CreateInstance(layers.FieldType.GetElementType(), 0));
        var clip = AudioClip.Create("Test output audio", 100, 1, 44100, false);
        typeof(MoneyPrinter).GetField("spawnMoneyAnchor", Private).SetValue(printer, outlet.transform);
        typeof(MoneyPrinterJobValidator).GetField("moneyOutputSound", Private).SetValue(printer, clip);
        typeof(MoneyPrinterJobValidator).GetField("takeMoneyAlarmSound", Private).SetValue(printer, alarm);
        typeof(MoneyPrinterJobValidator).GetField("takeMoneyLamp", Private).SetValue(printer, lamp);
        outlet.transform.SetPositionAndRotation(new Vector3(3, 4, 5), Quaternion.Euler(0, 35, 0));
        outlet.SetActive(true);

        var job = new Job(new List<Task>(), default(JobType), 150f, 600f, null, "TEST-FH-02",
            default(JobLicenses));
        typeof(Job).GetProperty("State").GetSetMethod(true).Invoke(job, new object[] { JobState.Completed });
        int before = pending.Count;
        printer.PrintPayment(job);
        if (pending.Count != before + 1)
            throw new InvalidOperationException("Completed order was not deferred before the print delay.");
        printer.StopAllCoroutines();
        var process = (IEnumerator)typeof(MoneyPrinterJobValidator).GetMethod("PrintMoneyProcess", Private)
            .Invoke(printer, new object[] { job });
        // Advance only the native output phase because there is no game audio world in this test.
        process.GetType().GetField("<>1__state", Private).SetValue(process, 2);
        process.MoveNext();
        var paper = (GameObject)typeof(MoneyPrinterJobValidator).GetField("lastPaymentMoney", Private).GetValue(printer);
        if (!paper || !paper.GetComponent(markerType) || paper.GetComponent(moneyType) ||
            !paper.GetComponent<PageBook>().PagesGenerated ||
            Vector3.Distance(paper.transform.position, outlet.transform.position) > 0.001f ||
            Quaternion.Angle(paper.transform.rotation, outlet.transform.rotation) > 0.01f ||
            Vector3.Distance(paper.transform.localScale, new Vector3(0.25f, 0.5f, 0.5f)) > 0.001f)
            throw new InvalidOperationException("The native cash outlet did not track a small, readable paper receipt.");
        var receiptControl = paper.GetComponent<DV.CabControls.ItemBase>();
        var resetScale = AccessTools.Method(typeof(DV.CabControls.ItemBase), "ResetScale");
        resetScale.Invoke(receiptControl, null);
        if (Vector3.Distance(paper.transform.localScale, new Vector3(0.25f, 0.5f, 0.5f)) > 0.001f)
            throw new InvalidOperationException("The native pickup scale reset enlarged the receipt.");
        var grabAnchor = paper.GetComponent<CustomNonVrGrabAnchor>();
        var nativeAnchor = Resources.Load<GameObject>("ReceiptBooklet").GetComponent<CustomNonVrGrabAnchor>();
        Vector3 offset = grabAnchor.GetGrabAnchor().Item1 - nativeAnchor.GetGrabAnchor().Item1;
        if (offset.x >= 0f || offset.z <= 0f)
            throw new InvalidOperationException("The desktop receipt anchor does not move inward and forward.");
        var takeFlag = typeof(MoneyPrinterJobValidator).GetField("takeMoneyFlag", Private);
        if (!(bool)takeFlag.GetValue(printer))
            throw new InvalidOperationException("The cash outlet pickup reminder was not armed.");
        typeof(MoneyPrinterJobValidator).GetMethod("OnTriggerExit", Private)
            .Invoke(printer, new object[] { paper.GetComponent<Collider>() });
        if ((bool)takeFlag.GetValue(printer))
            throw new InvalidOperationException("The native pickup reminder did not clear for the receipt.");
        UnityEngine.Object.Destroy(paper);
        UnityEngine.Object.Destroy(clip);
        mod.Logger.Log("Validator: original report path unpatched, wages deferred, small receipt at cash anchor, compact pickup scale and offset, native pickup reminder verified.");
    }
}

public sealed class ProbeInventory : Inventory
{
    public override bool IsVREnabled() => false;
    protected override Transform GetPlayerTransform() => transform;
    protected override bool IsEssential(GameObject item) => false;
    protected override bool IsGrabbed(GameObject item) => false;
    protected override bool IsPlaceableInBelt(GameObject item) => false;
    protected override void ForceEndInteraction(GameObject item) {}
    protected override void AssignInventoryLayer(GameObject item) {}
    protected override void AssignWorldItemLayer(GameObject item) {}
    protected override bool IsValidItem(GameObject item) => item;
    protected override bool IsTwoHanded(GameObject item) => false;
}
