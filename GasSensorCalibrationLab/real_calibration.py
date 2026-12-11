"""Field calibration transfer experiment; no CityAir data. See FIELD_STUDY.md."""
import argparse,hashlib,json
from pathlib import Path
import numpy as np
import pandas as pd
from sklearn.preprocessing import StandardScaler

DEVICES=("ECT01","ECT02","ECT06","ECT07")
FEATURES=["OX_diff","NO2_diff","OX_AE","NO2_AE","T","AH","T_AH"]
GASES=["NO2","O3"]
RAW=["AE_ch1","WE_ch1","AE_ch2","WE_ch2","Temp","RH"]
BUDGETS=(1,6,24,72,168)
START=pd.Timestamp("2024-04-01")
CUTOFF=pd.Timestamp("2024-06-01")
TEST_END=pd.Timestamp("2024-07-01")
DEV_END=pd.Timestamp("2024-05-01")
LAMBDAS=(.01,.1,1.,10.,100.)
RANKS=(1,2,3,4,5,6,7,8)

def audit_file(root,name,checks):
    p=root/name
    if hashlib.md5(p.read_bytes()).hexdigest()!=checks[name]: raise ValueError("checksum mismatch: "+name)
    return p

def read_reference(root,phase,checks):
    p=audit_file(root,f"ISSEP_{phase}.csv",checks)
    d=pd.read_csv(p,sep="," if phase=="c" else ";",encoding="utf-8")
    t=pd.to_datetime(d["date"],format="%Y-%m-%d %H:%M:%S" if phase=="c" else "%d-%m-%y %H:%M",errors="raise")
    y=pd.DataFrame({g:pd.to_numeric(d[f"Herstal_{g}_µg/m³"],errors="coerce") for g in GASES},index=d.index)
    y.index=t
    if y.index.duplicated().any(): raise ValueError("duplicate reference time")
    return y.replace([np.inf,-np.inf],np.nan).dropna().sort_index()

def load(root,device,phase,checks,alignment):
    name=f"{device}_{phase}{'_sd' if device in ('ECT01','ECT06') else ''}.csv"
    p=audit_file(root,name,checks)
    d=pd.read_csv(p,sep=";",encoding="latin1",low_memory=False,usecols=["Time",*RAW])
    t=pd.to_datetime(d.Time,format="%d-%m-%y %H:%M",errors="raise")
    x=d[RAW].apply(pd.to_numeric,errors="coerce").replace([np.inf,-np.inf],np.nan).dropna()
    x=x[x.RH.between(0,100)&x.Temp.between(-40,60)]
    x.index=t[x.index]
    # SD instruments carry two readings per minute without seconds. Average
    # within minute first, then require at least 24 distinct minutes/30.
    m=x.groupby(level=0).mean()
    f=pd.DataFrame(index=m.index)
    f["OX_diff"]=m.WE_ch1-m.AE_ch1
    f["NO2_diff"]=m.WE_ch2-m.AE_ch2
    f["OX_AE"]=m.AE_ch1;f["NO2_AE"]=m.AE_ch2
    f["T"]=m.Temp
    f["AH"]=216.7*(m.RH/100)*6.112*np.exp(17.62*m.Temp/(243.12+m.Temp))/(m.Temp+273.15)
    f["T_AH"]=f["T"]*f["AH"]
    a=f.resample("30min",closed="left",label="right" if alignment=="end" else "left").mean()
    n=f.resample("30min",closed="left",label="right" if alignment=="end" else "left").size()
    a=a[n>=24]
    ref=read_reference(root,phase,checks)
    joined=a.join(ref,how="inner").dropna()
    # Normalize both conventions to physical sensor-bin start, after matching reference label.
    # Source metadata does not resolve label convention or timezone.
    if alignment=="end": joined.index=joined.index-pd.Timedelta(minutes=30)
    lo,hi=(START,CUTOFF) if phase=="c" else (CUTOFF,TEST_END)
    joined=joined[(joined.index>=lo)&(joined.index+pd.Timedelta(minutes=30)<=hi)]
    return joined,{"raw_rows":len(d),"complete_rows":len(x),"distinct_complete_minutes":len(m),"valid_sensor_bins":len(a),"joined":len(joined)}

def common(data):
    idx=data[DEVICES[0]].index
    for d in DEVICES[1:]:idx=idx.intersection(data[d].index)
    return {d:data[d].loc[idx].sort_index() for d in DEVICES}

def xy(frame,scale):
    return np.column_stack([np.ones(len(frame)),scale.transform(frame[FEATURES])]),frame[GASES].to_numpy()

def source_fit(frames):
    f=pd.concat(frames)
    scale=StandardScaler().fit(f[FEATURES])
    X,Y=xy(f,scale)
    b=np.linalg.lstsq(X,Y,rcond=1e-10)[0]
    return scale,b

def correction(X,Y,b,method,hp=None):
    R=Y-X@b
    if method=="none":return b.copy()
    if method=="reference_mean":
        q=np.zeros_like(b);q[0]=Y.mean(axis=0);return q
    if method=="offset":
        q=b.copy();q[0]+=R.mean(axis=0);return q
    if method=="affine":
        q=b.copy()
        pred=X@b
        for j in range(2):
            a,g=np.linalg.lstsq(np.c_[np.ones(len(X)),pred[:,j]],Y[:,j],rcond=1e-10)[0]
            q[:,j]*=g;q[0,j]+=a
        return q
    U,s,Vt=np.linalg.svd(X,full_matrices=False)
    if method=="full":
        # local fit from scratch (minimum norm in scaled coordinates)
        return np.linalg.lstsq(X,Y,rcond=1e-10)[0]
    if method=="ridge":w=s/(s*s+float(hp))
    elif method=="tsvd":
        w=np.zeros_like(s);mask=(np.arange(len(s))<int(hp))&(s>s[0]*1e-10);w[mask]=1/s[mask]
    else:raise ValueError(method)
    return b+(Vt.T*w)@(U.T@R)

def score(y,p):
    e=np.maximum(p,0)-y
    return {g:{"mae":float(abs(e[:,j]).mean()),"rmse":float(np.sqrt(np.mean(e[:,j]**2))),"bias":float(e[:,j].mean()),"negative_fraction":float(np.mean(p[:,j]<0))} for j,g in enumerate(GASES)}

def prefix(frame,h):
    return frame[(frame.index>=START)&(frame.index<START+pd.Timedelta(hours=h))]

def tune(cal,src):
    # nested source-only pseudo-transfer; learn source model after excluding pseudo-target,
    # source training before May 1; source target adaptation April, score May.
    loss={(m,k):[] for m,grid in [("ridge",LAMBDAS),("tsvd",RANKS)] for k in grid}
    for target in src:
        scale,b=source_fit([cal[d][cal[d].index<DEV_END] for d in src if d!=target])
        val=cal[target][cal[target].index>=DEV_END]
        xv,yv=xy(val,scale)
        for h in BUDGETS:
            f=prefix(cal[target],h)
            if len(f)<2:continue
            x,y=xy(f,scale)
            for (method,k),vals in loss.items():
                vals.append(float(np.mean(abs(np.maximum(xv@correction(x,y,b,method,k),0)-yv))))
    return {m:min((k for mm,k in loss if mm==m),key=lambda k:np.mean(loss[m,k])) for m in ("ridge","tsvd")}

def forward_diag(frame):
    # conditional linear forward model on raw differential voltages.
    # gas effects plus climate offsets; data-driven, not a physical proof.
    c=frame[GASES].to_numpy();cl=frame[["T","AH","T_AH"]].to_numpy()
    Z=np.c_[np.ones(len(c)),c,cl]
    y=frame[["OX_diff","NO2_diff"]].to_numpy()
    beta=np.linalg.lstsq(Z,y,rcond=1e-10)[0]
    res=y-Z@beta
    noise=np.sqrt(np.mean(res**2,axis=0));J=beta[1:3].T
    s=np.linalg.svd(J/np.maximum(noise[:,None],1e-12),compute_uv=False)
    return {"J_mV_per_ug_m3":J.tolist(),"residual_rms_mV":noise.tolist(),"weighted_singular_values":s.tolist(),"condition":float(s[0]/s[-1])}

def run(root,alignment):
    record=json.loads((root/"record.json").read_text())
    checks={f["key"]:f["checksum"].split(":")[1] for f in record["files"]}
    cal={};test={};audit={}
    for d in DEVICES:
        cal[d],ac=load(root,d,"c",checks,alignment);test[d],av=load(root,d,"v",checks,alignment)
        audit[d]={"cal":ac,"test":av}
    cal=common(cal);test=common(test)
    if min(len(cal[d]) for d in DEVICES)<100 or min(len(test[d]) for d in DEVICES)<100:raise ValueError("insufficient common coverage")
    assert max(cal[DEVICES[0]].index)<min(test[DEVICES[0]].index)
    rows=[];diagnostics={};tuning={}
    for d in DEVICES:
        src=[x for x in DEVICES if x!=d]
        hp=tune(cal,src);tuning[d]=hp
        scale,b=source_fit([cal[x] for x in src])
        xt,yt=xy(test[d],scale)
        diagnostics[d]=forward_diag(cal[d])
        for h in BUDGETS:
            f=prefix(cal[d],h);n=len(f)
            if n<2:continue
            x,y=xy(f,scale);s=np.linalg.svd(x,compute_uv=False)
            for m in ("none","reference_mean","offset","affine","full","ridge","tsvd"):
                pred=xt@correction(x,y,b,m,hp.get(m))
                rows.append({"device":d,"hours":h,"n":n,"adaptation_bin_starts":[str(t) for t in f.index],"rank":int(np.linalg.matrix_rank(x)),"singular_values":s.tolist(),"method":m,"metrics":score(yt,pred)})
    agg=[]
    for h in BUDGETS:
        for m in ("none","reference_mean","offset","affine","full","ridge","tsvd"):
            q=[r for r in rows if r["hours"]==h and r["method"]==m]
            if len(q)==4:
                agg.append({"hours":h,"method":m,"devices":len(q),"mean_mae":{g:float(np.mean([r["metrics"][g]["mae"] for r in q])) for g in GASES}})
    return {"alignment":alignment,"dataset":"Falzone 2024 DOI 10.5281/zenodo.13837682","license":record["metadata"].get("license"),"audit":audit,
      "common_calibration_rows":len(cal[DEVICES[0]]),"common_test_rows":len(test[DEVICES[0]]),
      "cal_range":[str(cal[DEVICES[0]].index.min()),str(cal[DEVICES[0]].index.max())],"test_range":[str(test[DEVICES[0]].index.min()),str(test[DEVICES[0]].index.max())],
      "tuning":tuning,"forward_diagnostics":diagnostics,"rows":rows,"summary":agg}

def main():
    p=argparse.ArgumentParser();p.add_argument("--data",type=Path,required=True);p.add_argument("--out",type=Path,default=Path("results"));a=p.parse_args()
    a.out.mkdir(exist_ok=True,parents=True)
    r=[run(a.data,m) for m in ("end","start")]
    (a.out/"field_results.json").write_text(json.dumps(r,indent=2,allow_nan=False))
    for d in r:
        print(d["alignment"],d["common_calibration_rows"],d["common_test_rows"],d["cal_range"],d["test_range"],flush=True)
        for x in d["summary"]:print(x,flush=True)
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    fig,axes=plt.subplots(1,2,figsize=(11,4))
    for ax,g in zip(axes,GASES):
        for m in ("none","reference_mean","offset","affine","full","ridge","tsvd"):
            q=[x for x in r[0]["summary"] if x["method"]==m]
            ax.plot([x["hours"] for x in q],[x["mean_mae"][g] for x in q],marker="o",label=m)
        ax.set_xscale("log");ax.set_xlabel("Elapsed calibration hours");ax.set_ylabel("MAE (µg/m³)");ax.set_title(g);ax.grid(alpha=.2);ax.legend(fontsize=8)
    fig.suptitle("Four device folds, fixed June sensor intervals; end-label assumption")
    fig.tight_layout();fig.savefig(a.out/"field_transfer.png",dpi=150)
if __name__=="__main__":main()
