using Microsoft.Data.Sqlite;

sealed record ReportRow(string Dimension, string Key, long Qty, long Revenue, long Cogs, long Commission, long Logistics, long Advertising, long Expenses, long Profit);
sealed class SqliteStore(string dbPath, string sqlPath)
{
    private SqliteConnection Open()
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = dbPath, DefaultTimeout = 5 }.ToString());
        db.Open(); return db;
    }
    private static SqliteCommand Command(SqliteConnection db, SqliteTransaction? tx, string sql, params object[] values)
    {
        var cmd = db.CreateCommand(); cmd.Transaction = tx; cmd.CommandText = sql;
        for (int i = 0; i < values.Length; i++) cmd.Parameters.AddWithValue("$p" + i, values[i]);
        return cmd;
    }
    private static void Exec(SqliteConnection db, SqliteTransaction? tx, string sql, params object[] values)
    {
        using var cmd = Command(db, tx, sql, values); cmd.ExecuteNonQuery();
    }
    private static void Insert(SqliteConnection db, SqliteTransaction tx, Operation o) =>
        Exec(db, tx, "INSERT INTO operations VALUES($p0,$p1,$p2,$p3,$p4,$p5,$p6,$p7,$p8,$p9)", o.Id, o.Date, o.Kind, o.Product, o.Market, o.Qty, o.Unit, o.Commission, o.Logistics, o.Advertising);
    private static List<Operation> Load(SqliteConnection db, SqliteTransaction? tx = null)
    {
        using var cmd = Command(db, tx, "SELECT id,date,kind,product,market,qty,unit,commission,logistics,advertising FROM operations ORDER BY id");
        using var r = cmd.ExecuteReader(); var rows = new List<Operation>();
        while (r.Read()) rows.Add(new(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetInt32(5), r.GetInt64(6), r.GetInt64(7), r.GetInt64(8), r.GetInt64(9)));
        return rows;
    }
    private static void Facts(SqliteConnection db, SqliteTransaction tx, IEnumerable<Sale> rows)
    {
        Exec(db, tx, "DELETE FROM sale_facts");
        using var cmd = Command(db, tx, "INSERT INTO sale_facts VALUES($p0,$p1,$p2,$p3,$p4,$p5,$p6,$p7,$p8,$p9)", 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        foreach (var s in rows)
        {
            object[] values = [s.Id, s.Date, s.Product, s.Market, s.Qty, s.Revenue, s.Cogs, s.Commission, s.Logistics, s.Advertising];
            for (int i = 0; i < values.Length; i++) cmd.Parameters[i].Value = values[i];
            cmd.ExecuteNonQuery();
        }
    }
    public Operation Add(NewOperation input)
    {
        using var db = Open(); using var tx = db.BeginTransaction();
        var ops = Load(db, tx);
        var o = input.ToOperation(ops.Count == 0 ? 1 : checked(ops.Max(x => x.Id) + 1));
        Fifo.Validate(o); ops.Add(o);
        var calculated = Fifo.Run(ops, "9999-12-31");
        Insert(db, tx, o); Facts(db, tx, calculated.Sales); tx.Commit(); return o;
    }
    public void Reset(List<Operation> seed)
    {
        using var db = Open(); using var tx = db.BeginTransaction();
        Exec(db, tx, "DELETE FROM operations"); foreach (var o in seed) Insert(db, tx, o);
        Facts(db, tx, Fifo.Run(seed, "9999-12-31").Sales); tx.Commit();
    }
    private List<ReportRow> Report(SqliteConnection db, SqliteTransaction tx, string from, string to)
    {
        using var cmd = Command(db, tx, File.ReadAllText(sqlPath));
        cmd.Parameters.AddWithValue(":from", from); cmd.Parameters.AddWithValue(":to", to);
        using var r = cmd.ExecuteReader(); var rows = new List<ReportRow>();
        while (r.Read()) rows.Add(new(r.GetString(0), r.GetString(1), r.GetInt64(2), r.GetInt64(3), r.GetInt64(4), r.GetInt64(5), r.GetInt64(6), r.GetInt64(7), r.GetInt64(8), r.GetInt64(9)));
        return rows;
    }
    public (List<Operation> Operations, List<ReportRow> Summary) ReadReport(string from, string to)
    {
        using var db = Open(); using var tx = db.BeginTransaction(deferred: true);
        var ops = Load(db, tx); var report = Report(db, tx, from, to);
        tx.Commit(); return (ops, report);
    }
    public void Initialize(List<Operation> seed)
    {
        using var db = Open();
        Exec(db, null, """
        CREATE TABLE IF NOT EXISTS operations(id INTEGER PRIMARY KEY,date TEXT NOT NULL,kind TEXT NOT NULL,product TEXT NOT NULL,market TEXT NOT NULL,qty INTEGER NOT NULL CHECK(qty>0),unit INTEGER NOT NULL CHECK(unit>=0),commission INTEGER NOT NULL CHECK(commission>=0),logistics INTEGER NOT NULL CHECK(logistics>=0),advertising INTEGER NOT NULL CHECK(advertising>=0));
        CREATE TABLE IF NOT EXISTS sale_facts(id INTEGER PRIMARY KEY,date TEXT NOT NULL,product TEXT NOT NULL,market TEXT NOT NULL,qty INTEGER NOT NULL,revenue INTEGER NOT NULL,cogs INTEGER NOT NULL,commission INTEGER NOT NULL,logistics INTEGER NOT NULL,advertising INTEGER NOT NULL);
        CREATE INDEX IF NOT EXISTS ix_facts_date_product_market ON sale_facts(date,product,market);
        CREATE TABLE IF NOT EXISTS initialized(id INTEGER PRIMARY KEY CHECK(id=1));
        """);
        using var tx = db.BeginTransaction();
        using var cmd = Command(db, tx, "SELECT COUNT(*) FROM initialized");
        if (Convert.ToInt64(cmd.ExecuteScalar()) == 0)
        {
            foreach (var o in seed) Insert(db, tx, o);
            Exec(db, tx, "INSERT INTO initialized VALUES(1)");
        }
        Facts(db, tx, Fifo.Run(Load(db, tx), "9999-12-31").Sales);
        tx.Commit();
    }
}
