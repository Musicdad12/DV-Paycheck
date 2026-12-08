using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using DV.Logic.Job;
using DV.ThingTypes;
using HarmonyLib;
using UnityEngine;

namespace DVPaycheck
{
    internal static class ValidatorReceipt
    {
        private static readonly ConditionalWeakTable<Job, OrderPay> deferredOrders =
            new ConditionalWeakTable<Job, OrderPay>();
        private static readonly AccessTools.FieldRef<MoneyPrinter, Transform> spawnAnchor =
            AccessTools.FieldRefAccess<MoneyPrinter, Transform>("spawnMoneyAnchor");

        [HarmonyPatch(typeof(MoneyPrinterJobValidator), nameof(MoneyPrinterJobValidator.PrintPayment))]
        private static class RecordPaymentPatch
        {
            private static void Prefix(Job job)
            {
                if (!Plugin.Enabled || job.State != JobState.Completed ||
                    deferredOrders.TryGetValue(job, out _))
                    return;

                Ledger ledger = Plugin.CurrentLedger();
                if (ledger == null)
                    return;

                var order = new OrderPay
                {
                    Order = job.ID,
                    Base = job.GetBasePaymentForTheJob(),
                    Bonus = job.GetBonusPaymentForTheJob(),
                    Total = job.GetWageForTheJob()
                };
                if (string.IsNullOrWhiteSpace(order.Order) || double.IsNaN(order.Total) ||
                    double.IsInfinity(order.Total) || order.Total < 0)
                {
                    Plugin.Log("Could not defer payment for order " + job.ID + " because its payroll data was invalid.");
                    return;
                }

                // Record the wage before the dispenser animation so it is already included in saves.
                ledger.Pending.Add(order);
                deferredOrders.Add(job, order);
                Plugin.Log("Deferred " + order.Order + " for " + MoneyText.Format(order.Total));
            }
        }

        private static GameObject SpawnPayment(MoneyPrinter printer, double amount, Job job)
        {
            if (!deferredOrders.TryGetValue(job, out OrderPay order))
                return printer.PrintMoney(amount);

            try
            {
                Transform anchor = spawnAnchor(printer);
                return PaperItem.CreateReceipt(Plugin.Name + " Receipt", new[] { PaperArt.Receipt(order) },
                    anchor.position, anchor.rotation, WorldMover.OriginShiftParent, scale: 0.5f).gameObject;
            }
            catch (Exception error)
            {
                // The wage is already in payroll, so a paper-printing failure must not dispense cash.
                Plugin.Log(error);
                return null;
            }
        }

        [HarmonyPatch]
        private static class CashOutletPatch
        {
            private static MethodBase TargetMethod() =>
                AccessTools.EnumeratorMoveNext(AccessTools.Method(typeof(MoneyPrinterJobValidator), "PrintMoneyProcess"));

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> input,
                MethodBase original)
            {
                var cash = AccessTools.Method(typeof(MoneyPrinter), nameof(MoneyPrinter.PrintMoney));
                var job = AccessTools.Field(original.DeclaringType, "job");
                var instructions = input.ToList();
                int index = instructions.FindIndex(instruction => instruction.Calls(cash));
                if (job?.FieldType != typeof(Job) || index < 0 ||
                    instructions.FindLastIndex(instruction => instruction.Calls(cash)) != index)
                    throw new InvalidOperationException("The Order Validator has an unexpected cash outlet implementation.");

                // The iterator uses the returned GameObject to control its pickup alarm and light.
                CodeInstruction call = instructions[index];
                var loadIterator = new CodeInstruction(OpCodes.Ldarg_0);
                loadIterator.labels.AddRange(call.labels);
                call.labels.Clear();
                instructions.Insert(index, loadIterator);
                instructions.Insert(index + 1, new CodeInstruction(OpCodes.Ldfld, job));
                call.opcode = OpCodes.Call;
                call.operand = AccessTools.Method(typeof(ValidatorReceipt), nameof(SpawnPayment));
                return instructions;
            }
        }
    }
}
