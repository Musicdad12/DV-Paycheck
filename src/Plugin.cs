using System;
using System.Linq;
using HarmonyLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityModManagerNet;

namespace DVPaycheck
{
    public static class Plugin
    {
        internal const string Name = "DV Paycheck";
        private const string SaveKey = "DV Paycheck";
        private static UnityModManager.ModEntry entry;
        private static bool enabled;
        private static SaveGameData activeSave;
        private static Ledger ledger;
        private static SaveGameData failedSave;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            entry = modEntry;
            var harmony = new Harmony(Name);
            try
            {
                PaperArt.Initialize(entry.Path);
                harmony.PatchAll(typeof(Plugin).Assembly);
                enabled = true;
                entry.OnToggle = OnToggle;
                return true;
            }
            catch (Exception error)
            {
                harmony.UnpatchAll(Name);
                Log(error);
                return false;
            }
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            enabled = value;
            if (!value)
                HomeCheck.Remove();
            return true;
        }

        internal static void Log(Exception error) => entry.Logger.Error(error.ToString());
        internal static void Log(string message) => entry.Logger.Log(message);

        internal static bool Enabled => enabled;

        internal static Ledger CurrentLedger()
        {
            var manager = SaveGameManager.Instance;
            return manager ? ReadLedger(manager.data) : null;
        }

        private static Ledger ReadLedger(SaveGameData save)
        {
            if (save == null || ReferenceEquals(save, failedSave))
                return null;
            if (ReferenceEquals(activeSave, save))
                return ledger;

            HomeCheck.Remove();
            activeSave = save;
            ledger = null;
            try
            {
                JToken data = save.GetJsonObject()[SaveKey];
                if (data != null && data.Type == JTokenType.String)
                    data = JObject.Parse(data.Value<string>());
                ledger = data == null ? new Ledger() : data.ToObject<Ledger>();
                if (ledger == null || ledger.Version != 1 || ledger.Pending == null ||
                    ledger.Pending.Any(order => order == null || string.IsNullOrWhiteSpace(order.Order) ||
                        double.IsNaN(order.Total) || double.IsInfinity(order.Total) || order.Total < 0))
                    throw new JsonSerializationException("Invalid DV Paycheck ledger.");
                return ledger;
            }
            catch (Exception error)
            {
                failedSave = save;
                ledger = null;
                Log(error);
                return null;
            }
        }

        internal static void SaveLedger(SaveGameData save)
        {
            Ledger current = ReadLedger(save);
            if (current != null)
                save.SetJObject(SaveKey, JObject.FromObject(current));
        }

        [HarmonyPatch(typeof(SaveGameManager), "UpdateInternalData")]
        private static class SavePatch
        {
            private static void Postfix(SaveGameManager __instance) => SaveLedger(__instance.data);
        }

        [HarmonyPatch(typeof(JobValidator), "Start")]
        private static class StartPatch
        {
            private static void Postfix(JobValidator __instance)
            {
                HomeCheck.EnsureMonitor(__instance);
            }
        }
    }
}
