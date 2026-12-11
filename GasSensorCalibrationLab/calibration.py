"""Independent synthetic calibration experiment. No actual sensor coefficients."""
from __future__ import annotations
import argparse, json
from pathlib import Path
import numpy as np
import pandas as pd
from scipy.optimize import least_squares, differential_evolution, nnls
from scipy.signal import lfilter
from sklearn.linear_model import Ridge
from sklearn.pipeline import make_pipeline
from sklearn.preprocessing import StandardScaler
from sklearn.ensemble import HistGradientBoostingRegressor

GASES = ["NO2_ppb", "O3_ppb"]
Y = ["sensor_0", "sensor_1", "sensor_2"]
F = ["temp_C", "RH_pct", *Y]
# g_NO2, g_O3, baseline, temperature offset, humidity offset, interaction, saturation, tau (samples)
LOW = np.array([.02,.02,-.6,-.5,-.5,-.5,.001,.5])
HIGH = np.array([2.5,2.5,.6,.5,.5,.5,.7,15.])
BASE = np.array([[1.15,.25,.08,.09,.06,.03,.16,3.],
                 [.32,1.05,-.05,-.07,.05,-.02,.22,5.],
                 [.75,.63,.02,.04,-.08,.04,.12,2.]])
def climate(temp, rh):
    t=np.asarray(temp); r=np.asarray(rh)
    # approximate saturation vapor pressure (hPa); absolute humidity (g/m^3)
    ah=216.7*(r/100)*6.112*np.exp(17.62*t/(243.12+t))/(t+273.15)
    return (t-20)/15, (ah-10)/10

def forward(c, t, h, p):
    g=c @ p[:2]
    z=p[2]+p[3]*t+p[4]*h+p[5]*t*h+g/(1+p[6]*g)
    a=np.exp(-1/p[7])
    # first sample assumed equilibrated; each session resets independently
    return lfilter([1-a],[1,-a],z,zi=[a*z[0]])[0]

def simulate(session, device, seed, n=360, drift=False, stress=False):
    rng=np.random.default_rng(seed)
    u=np.arange(n)
    # two independently changing gases; calibration levels in ppb
    c=np.column_stack([np.repeat(rng.uniform(.08,1.35,int(np.ceil(n/k))),k)[:n] for k in (19,27)])
    c=np.clip(c+.035*np.sin(u[:,None]/np.array([7.,11.])),0,1.5)
    temp=20+9*np.sin(u/53+rng.uniform(0,6))+rng.normal(0,.35,n)
    rh=55+23*np.cos(u/39+rng.uniform(0,6))+rng.normal(0,1.,n)
    rh=np.clip(rh,15,95)
    if stress: temp+=4
    t,h=climate(temp,rh)
    # deterministic device variation, not available to fitting or inference
    d=np.random.default_rng(810+device)
    p=BASE.copy()
    p[:,:2]*=d.uniform(.78,1.24,(3,2))
    p[:,2]+=d.uniform(-.07,.07,3)
    p[:,7]*=d.uniform(.75,1.3,3)
    out=np.column_stack([forward(c,t,h,v) for v in p])
    if stress: out+=.035*np.column_stack([h**2,-t**2,h*t])
    out+=rng.normal(0,.006,out.shape)
    if drift:
        q=np.maximum(u-n//2,0)/(n-n//2)
        out[:,0]+=.28*q
        out[:,1]*=1-.22*q
    return pd.DataFrame(dict(session=session,device=device,sample=u,temp_C=temp,RH_pct=rh,
         NO2_ppb=c[:,0]*100,O3_ppb=c[:,1]*100,**dict(zip(Y,out.T))))

def chunks(frame):
    return [d.sort_values("sample") for _,d in frame.groupby("session",sort=False)]

def validate(frame, reference=False):
    required=["session","sample",*F,*(GASES if reference else [])]
    if not set(required)<=set(frame): raise ValueError("missing required columns")
    if not np.isfinite(frame[required[1:]].to_numpy(dtype=float)).all(): raise ValueError("nonfinite")
    if not frame.temp_C.between(-20,55).all() or not frame.RH_pct.between(0,100).all(): raise ValueError("climate out of range")
    for d in chunks(frame):
        if not np.array_equal(d["sample"].to_numpy(),np.arange(len(d))): raise ValueError("session must start at zero, samples contiguous and unique")
    if reference and not frame[GASES].ge(0).all().all(): raise ValueError("negative reference")

def fit_physics(frame, global_search=True, initial=None):
    validate(frame,True)
    ss=[(d[GASES].to_numpy()/100,*climate(d.temp_C,d.RH_pct),d[Y].to_numpy()) for d in chunks(frame)]
    params=[]
    for j in range(3):
        def residual(p):
            return np.concatenate([forward(c,t,h,p)-y[:,j] for c,t,h,y in ss])
        # deterministic seeded global search over saturation and time constant,
        # optimizing remaining coefficients locally at every trial
        x0=np.array([.6,.6,0,0,0,0,.15,4.]) if initial is None else np.array(initial[j])
        if global_search:
            def objective(q):
                def res6(z): return residual(np.r_[z,q])
                f=least_squares(res6,x0[:6],bounds=(LOW[:6],HIGH[:6]),max_nfev=30)
                return float(np.mean(f.fun**2))
            opt=differential_evolution(objective,[(LOW[6],HIGH[6]),(LOW[7],HIGH[7])],
                    seed=93+j,popsize=5,maxiter=9,polish=False)
            x0[6:]=opt.x
        result=least_squares(residual,x0,bounds=(LOW,HIGH),max_nfev=150)
        if not result.success: raise RuntimeError(f"sensor {j}: {result.message}")
        params.append(result.x)
    return np.array(params)

def inverse(frame,p,lam=.02):
    validate(frame)
    p=np.asarray(p)
    if p.shape!=(3,8) or not np.isfinite(p).all() or (p<LOW).any() or (p>HIGH).any():
        raise ValueError("invalid calibration coefficients")
    A=p[:,:2]; condition=np.linalg.cond(A)
    if condition>50: raise ValueError(f"ill-conditioned sensor matrix: {condition:.1f}")
    a=np.exp(-1/p[:,7]); out=[]
    for d in chunks(frame):
        y=d[Y].to_numpy(); t,h=climate(d.temp_C,d.RH_pct)
        b=p[:,2]+t[:,None]*p[:,3]+h[:,None]*p[:,4]+(t*h)[:,None]*p[:,5]
        z=y.copy(); z[1:]=(y[1:]-a*y[:-1])/(1-a)
        s=z-b
        # avoid unstable saturation inverse outside demonstrated domain
        s=np.clip(s,0,.92/p[:,6]); v=s/(1-p[:,6]*s)
        M=np.vstack([A,np.sqrt(lam)*np.eye(2)])
        prev=np.zeros(2); preds=[]
        for k,r in enumerate(v):
            if k==0: prev=nnls(A,r)[0]
            prev=nnls(M,np.r_[r,np.sqrt(lam)*prev])[0]
            preds.append(prev*100)
        out.extend(preds)
    return np.array(out)

def features(frame, dynamic):
    validate(frame)
    out=[]
    for d in chunks(frame):
        t,h=climate(d.temp_C,d.RH_pct); y=d[Y].to_numpy()
        x=np.column_stack([y,t,h,t*h])
        if dynamic:
            lag=np.vstack([y[:1],y[:-1]])
            lag3=np.vstack([np.repeat(y[:1],min(3,len(y)),axis=0),y[:-3]]) if len(y)>3 else np.repeat(y[:1],len(y),axis=0)
            x=np.column_stack([x,lag,y-lag,y-lag3])
        out.append(x)
    return np.vstack(out)

def truth(frame): return np.vstack([d[GASES].to_numpy() for d in chunks(frame)])
def metrics(frame,pred):
    q=truth(frame); e=pred-q
    # transitions detected exclusively from reference for evaluation
    transitions=np.concatenate([np.r_[False,np.max(np.abs(np.diff(d[GASES].to_numpy(),axis=0)),axis=1)>15] for d in chunks(frame)])
    return {g:{"mae":float(np.mean(abs(e[:,j]))),"rmse":float(np.sqrt(np.mean(e[:,j]**2))),
               "bias":float(np.mean(e[:,j])),
               "step_mae":float(np.mean(abs(e[transitions,j]))) if transitions.any() else None} for j,g in enumerate(GASES)}
def avg_mae(frame,pred): return float(np.mean(np.abs(pred-truth(frame))))
def reference_residuals(frame,p):
    validate(frame,True); scores=[]
    for d in chunks(frame):
        c=d[GASES].to_numpy()/100; t,h=climate(d.temp_C,d.RH_pct)
        expected=np.column_stack([forward(c,t,h,v) for v in p])
        res=np.max(np.abs(d[Y].to_numpy()-expected),axis=1)
        scores.append(pd.Series(res).rolling(15,min_periods=15).mean().to_numpy())
    return np.concatenate(scores)
def save_model(path,p,lam):
    Path(path).write_text(json.dumps({"schema":1,"dt":"one sample","gas_order":GASES,
       "sensor_order":Y,"parameters":np.asarray(p).tolist(),"lambda":lam},indent=2))
def load_model(path):
    doc=json.loads(Path(path).read_text())
    if doc.get("schema")!=1 or doc.get("gas_order")!=GASES or doc.get("sensor_order")!=Y: raise ValueError("invalid model schema")
    p=np.asarray(doc["parameters"],float); lam=float(doc["lambda"])
    if p.shape!=(3,8) or not np.isfinite(p).all() or (p<LOW).any() or (p>HIGH).any() or not np.isfinite(lam) or not 0<=lam<=10:
        raise ValueError("invalid model parameters")
    return p,lam
def run(out):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    out=Path(out); out.mkdir(parents=True,exist_ok=True)
    tr=pd.concat([simulate("train_a",0,11),simulate("train_b",0,12),simulate("train_c",0,13)],ignore_index=True)
    va=simulate("validation",0,21)
    te=simulate("test",0,31)
    new_cal=simulate("new_cal",1,41,n=180)
    new_test=simulate("new_test",1,42)
    stress=simulate("stress",1,43,stress=True)
    drift=simulate("drift",0,51,drift=True)
    assert set(tr.session).isdisjoint(va.session) and set(tr.session).isdisjoint(te.session)
    p=fit_physics(tr)
    candidates=[0,.01,.05,.2,1.]
    lam=min(candidates,key=lambda v:avg_mae(va,inverse(va,p,v)))
    ridge=make_pipeline(StandardScaler(),Ridge(alpha=1.)).fit(features(tr,False),truth(tr))
    # independent estimator per gas, fixed configuration (no test tuning)
    ml=[HistGradientBoostingRegressor(max_iter=100,max_leaf_nodes=15,random_state=9).fit(features(tr,True),truth(tr)[:,j]) for j in range(2)]
    def predict(frame): return {"static_ridge":np.maximum(ridge.predict(features(frame,False)),0),
       "lag_aware_ml":np.maximum(np.column_stack([m.predict(features(frame,True)) for m in ml]),0),
       "parametric_inverse":inverse(frame,p,lam)}
    scores={name:{method:metrics(d,v) for method,v in predict(d).items()} for name,d in
        [("validation",va),("same_device_test",te),("new_device_test",new_test),("misspecified_stress",stress)]}
    pa=fit_physics(new_cal,global_search=False,initial=p)
    scores["new_device_test"]["adapted_parametric"]=metrics(new_test,inverse(new_test,pa,lam))
    # reference-bearing monitoring, not unsupervised: independent calibration threshold
    threshold=float(np.nanquantile(reference_residuals(va,p),.99))
    clean=reference_residuals(te,p); bad=reference_residuals(drift,p)
    alarm=np.flatnonzero(bad>threshold); onset=len(drift)//2
    after=alarm[alarm>=onset]
    report={"dataset":"synthetic only","seed_sessions":{"train":[11,12,13],"validation":21,"test":31,"new_cal":41,"new_test":42,"stress":43,"drift":51},
       "scores":scores,"lambda":lam,"mix_condition":float(np.linalg.cond(p[:,:2])),
       "drift":{"threshold":threshold,"clean_window_false_alarm_rate":float(np.mean(clean[np.isfinite(clean)]>threshold)),
       "pre_drift_alarm_count":int((alarm<onset).sum()),"detection_delay_samples":int(after[0]-onset) if len(after) else None},
       "limitations":"Synthetic assumptions; no instrument or field validation; reference required for monitoring; one nominal device and one held-out device; step lag assumes uniform sampling."}
    save_model(out/"model.json",p,lam); pp,ll=load_model(out/"model.json")
    np.testing.assert_allclose(inverse(te[F+["session","sample"]],pp,ll),inverse(te,p,lam))
    te[F+["session","sample"]].to_csv(out/"features.csv",index=False)
    (out/"metrics.json").write_text(json.dumps(report,indent=2,allow_nan=False))
    preds=predict(te); q=truth(te)
    fig,axes=plt.subplots(2,1,figsize=(10,6),sharex=True)
    for j,ax in enumerate(axes):
        ax.plot(q[:,j],label="reference",lw=1.5)
        for method,v in preds.items(): ax.plot(v[:,j],label=method,alpha=.75,lw=.9)
        ax.set_ylabel(GASES[j]); ax.legend(fontsize=7,ncol=2); ax.grid(alpha=.2)
    axes[1].set_xlabel("sample"); fig.suptitle("Synthetic independent session — nominal device"); fig.tight_layout();fig.savefig(out/"concentrations.png",dpi=140);plt.close(fig)
    fig,ax=plt.subplots(figsize=(9,3));ax.plot(clean,label="clean");ax.plot(bad,label="drift");ax.axhline(threshold,color="gray",ls="--",label="validation threshold");ax.axvline(onset,color="black",ls=":",label="injected drift onset");ax.set_ylabel("reference residual (sensor units)");ax.set_xlabel("sample");ax.legend();fig.tight_layout();fig.savefig(out/"drift.png",dpi=140);plt.close(fig)
    print(json.dumps(report,indent=2))
def main():
    ap=argparse.ArgumentParser(); sub=ap.add_subparsers(dest="cmd",required=True)
    a=sub.add_parser("experiment");a.add_argument("--out",default="results")
    b=sub.add_parser("infer");b.add_argument("--model",required=True);b.add_argument("--input",required=True);b.add_argument("--output",required=True)
    args=ap.parse_args()
    if args.cmd=="experiment": run(args.out)
    else:
        frame=pd.read_csv(args.input);p,lam=load_model(args.model)
        pred=inverse(frame,p,lam)
        ids=pd.concat(chunks(frame),ignore_index=True)[["session","sample"]].copy()
        ids[GASES]=pred;ids.to_csv(args.output,index=False)
if __name__=="__main__": main()
