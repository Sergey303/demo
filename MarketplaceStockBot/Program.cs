using System.Text.Json;

if (args.Contains("--self-test")) { Demo.Test(); return; }
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/api/snapshot", (bool? failure) => Demo.Run(failure == true));
app.Run();

record Product(string Sku, string OzonId, long WbId, string MarketId, int Threshold);
record Row(string Channel, string Sku, int? Quantity, int Threshold, string Status);
record Snapshot(Row[] Rows, string[] Errors, string TelegramPreview);
static class Demo
{
    static readonly Product[] Products = [
        new("BAG-BLACK", "oz-black", 1001, "ya-black", 3),
        new("BAG-BEIGE", "oz-beige", 1002, "ya-beige", 3),
        new("BAG-RED", "oz-red", 1003, "ya-red", 5)
    ];
    const string Ozon = """{"items":[{"offer_id":"oz-black","stocks":[{"type":"fbs","present":12,"reserved":3},{"type":"fbo","present":100,"reserved":0}]},{"offer_id":"oz-beige","stocks":[{"type":"fbs","present":3,"reserved":2}]},{"offer_id":"oz-red","stocks":[{"type":"fbs","present":7,"reserved":2}]}],"cursor":""}""";
    const string Wb = """{"stocks":[{"chrtId":1001,"amount":2},{"chrtId":1003,"amount":8}]}""";
    const string Market = """{"status":"OK","result":{"warehouses":[{"warehouseId":303,"offers":[{"offerId":"ya-black","stocks":[{"type":"FIT","count":10},{"type":"AVAILABLE","count":4}]},{"offerId":"ya-beige","stocks":[{"type":"AVAILABLE","count":0}]},{"offerId":"ya-red","stocks":[{"type":"AVAILABLE","count":12}]}]},{"warehouseId":999,"offers":[{"offerId":"ya-black","stocks":[{"type":"AVAILABLE","count":100}]}]}]}}""";
    static string S(JsonElement e, string k) => e.GetProperty(k).GetString() ?? throw new FormatException(k);
    static int N(JsonElement e, string k) => e.GetProperty(k).GetInt32() is var n && n >= 0 ? n : throw new FormatException(k);
    public static Dictionary<string,int> ReadOzon(string json)
    {
        using var d = JsonDocument.Parse(json); var root = d.RootElement;
        if (S(root,"cursor") != "") throw new FormatException("incomplete cursor");
        return root.GetProperty("items").EnumerateArray()
            .Select(e => (Key:S(e,"offer_id"), Values:e.GetProperty("stocks").EnumerateArray().Where(s=>S(s,"type")=="fbs").ToArray()))
            .Where(x=>x.Values.Length>0).ToDictionary(x=>x.Key,x=>x.Values.Length==1?Math.Max(0,N(x.Values[0],"present")-N(x.Values[0],"reserved")):throw new FormatException("ambiguous FBS entries"),StringComparer.Ordinal);
    }
    public static Dictionary<long,int> ReadWb(string json)
    {
        using var d=JsonDocument.Parse(json);
        return d.RootElement.GetProperty("stocks").EnumerateArray().ToDictionary(e=>e.GetProperty("chrtId").GetInt64(),e=>N(e,"amount"));
    }
    public static Dictionary<string,int> ReadMarket(string json)
    {
        using var d=JsonDocument.Parse(json);var root=d.RootElement;
        if(S(root,"status")!="OK")throw new FormatException("market status");
        var result=root.GetProperty("result");
        if(result.TryGetProperty("paging",out var p)&&p.TryGetProperty("nextPageToken",out var t)&&!string.IsNullOrEmpty(t.GetString()))throw new FormatException("incomplete page");
        return result.GetProperty("warehouses").EnumerateArray().Where(w=>N(w,"warehouseId")==303)
          .SelectMany(w=>w.GetProperty("offers").EnumerateArray()).Select(e=>(Key:S(e,"offerId"), Values:e.GetProperty("stocks").EnumerateArray().Where(s=>S(s,"type")=="AVAILABLE").ToArray()))
          .Where(x=>x.Values.Length>0).ToDictionary(x=>x.Key,x=>x.Values.Length==1?N(x.Values[0],"count"):throw new FormatException("duplicate available"),StringComparer.Ordinal);
    }
    public static Snapshot Run(bool failure=false)
    {
        var rows=new List<Row>();var errors=new List<string>();
        void Add(string channel,Func<Product,int?> select)
        {
            var batch=Products.Select(p=>{int? q=select(p);return new Row(channel,p.Sku,q,p.Threshold,q is null?"unknown":q==0?"out":q<=p.Threshold?"low":"ok");}).ToArray();
            rows.AddRange(batch);
        }
        void Read(string channel,Func<Func<Product,int?>> make)
        {
            try { Add(channel,make()); }
            catch(Exception e) when(e is FormatException or JsonException or KeyNotFoundException or ArgumentException or OverflowException or InvalidOperationException or HttpRequestException)
            { errors.Add(channel+": данные недоступны"); Add(channel,_=>null); }
        }
        Read("Ozon",()=>{var d=ReadOzon(Ozon);return p=>d.TryGetValue(p.OzonId,out var v)?v:null;});
        Read("WB",()=>{if(failure)throw new HttpRequestException("simulated 429");var d=ReadWb(Wb);return p=>d.TryGetValue(p.WbId,out var v)?v:null;});
        Read("Яндекс Маркет",()=>{var d=ReadMarket(Market);return p=>d.TryGetValue(p.MarketId,out var v)?v:null;});
        var preview="Остатки — тестовые данные\n"+string.Join("\n",rows.Where(r=>r.Status!="ok").Select(r=>$"{r.Channel} | {r.Sku}: {(r.Quantity is null?"нет данных":r.Quantity+" шт.")}"))+"\n"+string.Join("\n",errors);
        return new(rows.ToArray(),errors.ToArray(),preview);
    }
    public static void Test()
    {
        int passed=0;
        void Check(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);Console.WriteLine("PASS "+name);passed++;}
        void Reject(Action action,string name){try{action();}catch(FormatException){Check(true,name);return;}throw new Exception("FAIL "+name);}
        var s=Run();
        Row R(string c,string k)=>s.Rows.Single(r=>r.Channel==c&&r.Sku==k);
        Check(s.Rows.Length==9&&s.Errors.Length==0,"three channels, three SKUs");
        Check(R("Ozon","BAG-BLACK").Quantity==9,"Ozon FBS and reserve");
        Check(R("WB","BAG-BEIGE").Quantity is null,"missing is not zero");
        Check(R("Яндекс Маркет","BAG-BEIGE").Status=="out","true zero");
        Check(R("Яндекс Маркет","BAG-BLACK").Quantity==4,"selected warehouse and stock type");
        Check(R("Ozon","BAG-RED").Status=="low","threshold inclusive");
        Check(s.TelegramPreview.Contains("WB | BAG-BEIGE: нет данных"),"notification missing value");
        var failed=Run(true);
        Check(failed.Errors.Length==1&&failed.Rows.Where(r=>r.Channel=="WB").All(r=>r.Status=="unknown"),"429 isolated");
        Check(failed.Rows.Where(r=>r.Channel!="WB").SequenceEqual(s.Rows.Where(r=>r.Channel!="WB")),"other channels unchanged");
        Reject(()=>ReadOzon(Ozon.Replace("\"cursor\":\"\"","\"cursor\":\"next\"")),"incomplete cursor rejected");
        Reject(()=>ReadMarket(Market.Replace("\"status\":\"OK\"","\"status\":\"ERROR\"")),"upstream error rejected");
        Reject(()=>ReadWb(Wb.Replace("\"amount\":2","\"amount\":-2")),"negative stock rejected");
        Reject(()=>ReadOzon(Ozon.Replace("{\"type\":\"fbo\"", "{\"type\":\"fbs\"")),"ambiguous FBS rejected");
        Reject(()=>ReadMarket(Market.Replace("\"warehouses\":", "\"paging\":{\"nextPageToken\":\"next\"},\"warehouses\":")),"market incomplete page rejected");
        Reject(()=>ReadMarket(Market.Replace("{\"type\":\"FIT\"", "{\"type\":\"AVAILABLE\"")),"duplicate available rejected");
        Console.WriteLine($"{passed} checks passed");
    }
}
