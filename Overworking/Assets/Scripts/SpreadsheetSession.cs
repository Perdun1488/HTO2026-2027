using System;
using System.Collections.Generic;

public sealed class SpreadsheetSession : CampaignJobSession
{
    public enum Column { Discount, Tax, Total }
    public sealed class Order
    {
        public string Id { get; }
        public int Quantity { get; }
        public int Price { get; }
        public int Base => Quantity * Price;
        private readonly int[] expected;
        private readonly int[] current;
        private readonly int[] totals;

        internal Order(string id, int quantity, int price, int? discount = null, int? tax = null, int? total = null)
        {
            Id = id;
            Quantity = quantity;
            Price = price;
            int correctDiscount = id[0] == 'R' ? 10 : id[0] == 'W' ? 20 : 0;
            int correctTax = id[0] == 'R' ? 0 : id[0] == 'W' ? 10 : 20;
            int correctTotal = Calculate(Base, correctDiscount, correctTax);
            expected = new[] { correctDiscount, correctTax, correctTotal };
            current = new[] { discount ?? correctDiscount, tax ?? correctTax, total ?? correctTotal };

            var options = new List<int> { correctTotal };
            foreach (int candidate in new[] { current[2], Base, Calculate(Base, 0, correctTax),
                     Calculate(Base, correctDiscount, 0), Calculate(Base, 10, 10), Calculate(Base, 20, 20) })
            {
                if (!options.Contains(candidate)) options.Add(candidate);
                if (options.Count == 4) break;
            }
            options.Sort();
            totals = options.ToArray();
        }

        public int Value(Column column) => current[(int)column];
        public IEnumerable<int> Options(Column column) => column == Column.Total ? totals : Rates;
        public bool Correct => current[0] == expected[0] && current[1] == expected[1] && current[2] == expected[2];
        internal void Edit(Column column, int value)
        {
            foreach (int option in Options(column))
                if (option == value) { current[(int)column] = value; break; }
        }
    }

    private static readonly int[] Rates = { 0, 10, 20 };
    private readonly Order[] orders =
    {
        new Order("R-101", 4, 500, total: 2000),
        new Order("W-004", 3, 500, discount: 10, total: 1485),
        new Order("S-211", 2, 400, tax: 10),
        new Order("R-108", 5, 200),
        new Order("W-210", 1, 1000, total: 800),
        new Order("S-330", 6, 300),
        new Order("R-142", 3, 300),
        new Order("W-248", 2, 700)
    };

    public SpreadsheetSession() => Shuffle(orders);
    public int Count => orders.Length;
    public Order At(int row) => orders[row];
    public int LastIncorrect { get; private set; } = -1;
    public string FirstIncorrect => Array.Find(orders, order => !order.Correct)?.Id;
    public override int ArtifactVersion => Code == null ? 0 : 2;
    public static int Calculate(int basis, int discount, int tax) => basis * (100 - discount) / 100 * (100 + tax) / 100;

    public void Edit(int row, Column column, int value)
    {
        if (Code != null || (uint)row >= orders.Length || (uint)column > (uint)Column.Total) return;
        orders[row].Edit(column, value);
        LastIncorrect = -1;
        Touch();
    }

    public void Check()
    {
        if (Code != null) return;
        LastIncorrect = Array.FindAll(orders, order => !order.Correct).Length;
        if (LastIncorrect == 0) Finish("AUD");
        else Reject();
    }
}
