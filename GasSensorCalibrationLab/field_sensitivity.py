"""Post-hoc sensitivity to six calendar starts, not independent confirmation."""
import argparse,json
from pathlib import Path
import numpy as np
import pandas as pd
from real_calibration import DEVICES, GASES, load, common, source_fit, xy, correction, score, tune
def run(root,out):
    record=json.loads((root/"record.json").read_text())
    checks={f["key"]:f["checksum"].split(":")[1] for f in record["files"]}
    cal=common({d:load(root,d,"c",checks,"end")[0] for d in DEVICES})
    te=common({d:load(root,d,"v",checks,"end")[0] for d in DEVICES})
    starts=pd.date_range("2024-04-01",periods=6,freq="7D")
    rows=[]
    for d in DEVICES:
        src=[x for x in DEVICES if x!=d]
        scale,b=source_fit([cal[x] for x in src]);hp=tune(cal,src)
        xt,yt=xy(te[d],scale)
        for start in starts:
            for h in (1,6,24,168):
                f=cal[d][(cal[d].index>=start)&(cal[d].index<start+pd.Timedelta(hours=h))]
                if len(f)<2:continue
                x,y=xy(f,scale)
                for m in ("none","reference_mean","offset","full","ridge","tsvd"):
                    p=xt@correction(x,y,b,m,hp.get(m))
                    rows.append({"device":d,"start":str(start),"hours":h,"n":len(f),"method":m,"metrics":score(yt,p)})
    # same test period reused; no independent trials or inferential p-value
    summary=[]
    for h in (1,6,24,168):
        for m in ("none","reference_mean","offset","full","ridge","tsvd"):
            q=[r for r in rows if r["hours"]==h and r["method"]==m]
            if q:
                summary.append({"hours":h,"method":m,"device_start_cases":len(q),
                    "MAE":{g:{"mean":float(np.mean([r["metrics"][g]["mae"] for r in q])),
                    "min":float(np.min([r["metrics"][g]["mae"] for r in q])),
                    "max":float(np.max([r["metrics"][g]["mae"] for r in q]))} for g in GASES}})
    (out/"field_sensitivity.json").write_text(json.dumps({"status":"post-hoc sensitivity, shared station and reused test; descriptive only","rows":rows,"summary":summary},indent=2,allow_nan=False))
    for r in summary:print(r)
if __name__=="__main__":
    p=argparse.ArgumentParser();p.add_argument("--data",type=Path,required=True);p.add_argument("--out",type=Path,default=Path("results"));a=p.parse_args();run(a.data,a.out)
