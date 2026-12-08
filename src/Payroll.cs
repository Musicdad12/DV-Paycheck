using System;
using System.Collections.Generic;
using System.Globalization;

namespace DVPaycheck
{
    internal sealed class OrderPay
    {
        public string Order;
        public double Base;
        public double Bonus;
        public double Total;
    }

    internal sealed class Ledger
    {
        public int Version = 1;
        public List<OrderPay> Pending = new List<OrderPay>();

        internal double Total
        {
            get
            {
                double total = 0;
                foreach (OrderPay order in Pending)
                    total += order.Total;
                return total;
            }
        }
    }

    internal static class MoneyText
    {
        private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");

        internal static string Format(double amount, bool cents = false)
        {
            return amount.ToString(cents ? "C2" : "$#,0.##;-$#,0.##;$0", Us);
        }
    }
}
