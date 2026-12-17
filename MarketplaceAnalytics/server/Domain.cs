using System.Text.Json.Serialization;
using System.Globalization;

record Operation(int Id, string Date, string Kind, string Product, string Market, int Qty, long Unit, long Commission, long Logistics, long Advertising);
record Allocation(int ReceiptId, string Date, int Qty, long Unit) { public long Value => Qty * Unit; }
record Sale(int Id, string Date, string Product, string Market, int Qty, long Unit, long Commission, long Logistics, long Advertising, List<Allocation> Allocations)
{
    public long Revenue => Qty * Unit; public long Cogs => Allocations.Sum(a => a.Value); public long Expenses => Commission + Logistics + Advertising; public long Profit => Revenue - Cogs - Expenses;
}
record Stock(string Product, long Qty, long Value, List<Allocation> Lots);
record Calculation(List<Sale> Sales, List<Stock> Stock);
static class Fifo
{
    public static bool ValidDate(string? date) => DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    public static void Validate(Operation o)
    {
        if (!ValidDate(o.Date) || o.Product is not ("A" or "B") || o.Kind is not ("receipt" or "sale") || o.Qty is < 1 or > 1000000 || o.Unit is < 0 or > 100000000000 || o.Commission is < 0 or > 100000000000 || o.Logistics is < 0 or > 100000000000 || o.Advertising is < 0 or > 100000000000 || (o.Kind == "sale" && o.Market is not ("Ozon" or "WB")) || (o.Kind == "receipt" && (o.Market != "" || o.Commission != 0 || o.Logistics != 0 || o.Advertising != 0))) throw new InvalidDataException("Проверьте дату, товар, количество, площадку и суммы.");
    }
    public static Calculation Run(IEnumerable<Operation> operations, string to)
    {
        var lots = new Dictionary<string, LinkedList<Allocation>> { { "A", new() }, { "B", new() } };
        var sales = new List<Sale>();
        // Bound the whole ledger so every JSON integer and financial subtotal stays exact in JS.
        const long maxSafeInteger = 9007199254740991L;
        long amountBudget = 0;

        foreach (var o in operations.Where(x => string.CompareOrdinal(x.Date, to) <= 0).OrderBy(x => x.Date, StringComparer.Ordinal).ThenBy(x => x.Kind == "receipt" ? 0 : 1).ThenBy(x => x.Id))
        {
            Validate(o);
            long amount = o.Qty * o.Unit + o.Commission + o.Logistics + o.Advertising;
            if (amount > maxSafeInteger - amountBudget) throw new InvalidDataException("Превышен безопасный диапазон денежных сумм.");
            amountBudget += amount;
            var q = lots[o.Product];
            if (o.Kind == "receipt") { q.AddLast(new Allocation(o.Id, o.Date, o.Qty, o.Unit)); continue; }
            int remaining = o.Qty; var used = new List<Allocation>();
            while (remaining > 0)
            {
                if (q.Count == 0) throw new InvalidDataException($"Недостаточно товара {o.Product} на {o.Date} (продажа #{o.Id}).");
                var l = q.First!.Value; q.RemoveFirst(); int take = Math.Min(remaining, l.Qty); remaining -= take;
                used.Add(l with { Qty = take });
                if (l.Qty > take) q.AddFirst(l with { Qty = l.Qty - take });
            }
            sales.Add(new(o.Id, o.Date, o.Product, o.Market, o.Qty, o.Unit, o.Commission, o.Logistics, o.Advertising, used));
        }
        return new(sales, lots.Select(x => new Stock(x.Key, x.Value.Sum(a => (long)a.Qty), x.Value.Sum(a => a.Value), x.Value.ToList())).ToList());
    }
}

// Explicit input DTO: absent fields must not silently become zero.
record NewOperation([property: JsonRequired] string Date, [property: JsonRequired] string Kind, [property: JsonRequired] string Product, [property: JsonRequired] string Market, [property: JsonRequired] int Qty, [property: JsonRequired] long Unit, [property: JsonRequired] long Commission, [property: JsonRequired] long Logistics, [property: JsonRequired] long Advertising)
{
    public Operation ToOperation(int id) => new(id, Date, Kind, Product, Market, Qty, Unit, Commission, Logistics, Advertising);
}
