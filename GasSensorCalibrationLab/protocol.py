"""Replication protocol: independent synthetic devices, fixed seed schedule, paired perturbations.
The initial experiment is retained in results/. This is a follow-up after its review.
"""
import argparse,json
from pathlib import Path
import numpy as np
import pandas as pd
from scipy.optimize import least_squares
from sklearn.linear_model import Ridge
from sklearn.pipeline import make_pipeline
from sklearn.preprocessing import StandardScaler
from sklearn.ensemble import HistGradientBoostingRegressor
from calibration import (GASES,Y,F,simulate,fit_physics,inverse,features,truth,chunks,
                         climate,validate,reference_residuals,avg_mae,metrics)

def state_inverse(frame,p,penalty):
    """Causal sensor-space regularization; bounded concentrations; predicted state carried within session."""
    validate(frame)
    a=np.exp(-1/p[:,7]); A=p[:,:2]; beta=p[:,6]
    output=[]
    for d in chunks(frame):
        y=d[Y].to_numpy()
        t,h=climate(d.temp_C,d.RH_pct)
        offsets=p[:,2]+t[:,None]*p[:,3]+h[:,None]*p[:,4]+(t*h)[:,None]*p[:,5]
        previous=np.array([.5,.5]); sensor_state=None
        for k,obs in enumerate(y):
            # for an equilibrated first measurement, state equals steady response
            gain=np.ones(3) if sensor_state is None else 1-a
            carry=np.zeros(3) if sensor_state is None else a*sensor_state
            weight=0.0 if k==0 else penalty
            def calc(c):
                g=A@c
                return carry+gain*(offsets[k]+g/(1+beta*g))
            def residual(c): return np.r_[calc(c)-obs, np.sqrt(weight)*(c-previous)]
            def jac(c):
                return np.vstack([(gain/(1+beta*(A@c))**2)[:,None]*A,np.sqrt(weight)*np.eye(2)])
            r=least_squares(residual,previous,jac=jac,bounds=(0,1.6),max_nfev=30)
            if not r.success: raise RuntimeError("state inverse failed: "+r.message)
            previous=r.x
            # carry predicted state; not an exact Kalman filter. Smooth innovation conservatively.
            sensor_state=calc(previous)+.35*(obs-calc(previous))
            output.append(100*previous)
    return np.array(output)

def concat(xs): return pd.concat(xs,ignore_index=True)
def preds(frame,models): return {n:np.clip(m(frame),0,None) for n,m in models.items()}
def data_models(frame,dev):
    y=truth(frame)
    models={}; choices={}
    for dyn in (False,True):
        suffix="lag" if dyn else "static"
        X=features(frame,dyn)
        for family in ("ridge","boost"):
            best=None
            for hp in ([.1,1.,10.] if family=="ridge" else [7,15,31]):
                if family=="ridge":
                    m=make_pipeline(StandardScaler(),Ridge(alpha=hp)).fit(X,y)
                    fn=lambda f,m=m,dyn=dyn:m.predict(features(f,dyn))
                else:
                    ms=[HistGradientBoostingRegressor(max_iter=100,max_leaf_nodes=hp,random_state=19).fit(X,y[:,j]) for j in range(2)]
                    fn=lambda f,ms=ms,dyn=dyn:np.column_stack([m.predict(features(f,dyn)) for m in ms])
                # equal three-candidate budget, validation only
                v=avg_mae(dev,np.clip(fn(dev),0,None))
                if best is None or v<best[0]: best=(v,hp,fn)
            name=family+"_"+suffix
            choices[name]=best[1];models[name]=best[2]
    return models,choices

def fit_fixed_data(frame,choices):
    y=truth(frame); models={}
    for name,hp in choices.items():
        family,suffix=name.split("_");dyn=suffix=="lag";X=features(frame,dyn)
        if family=="ridge":
            m=make_pipeline(StandardScaler(),Ridge(alpha=hp)).fit(X,y)
            models[name]=lambda f,m=m,dyn=dyn:m.predict(features(f,dyn))
        else:
            ms=[HistGradientBoostingRegressor(max_iter=100,max_leaf_nodes=hp,random_state=19).fit(X,y[:,j]) for j in range(2)]
            models[name]=lambda f,ms=ms,dyn=dyn:np.column_stack([m.predict(features(f,dyn)) for m in ms])
    return models

def paired_stress(clean):
    # same concentrations, noise and timestamps; inject only omitted sensor climate term
    d=clean.copy();t,h=climate(d.temp_C,d.RH_pct)
    d[Y]=d[Y].to_numpy()+.035*np.column_stack([h**2,-t**2,h*t])
    return d

def onset_events(scores,threshold,run=5):
    """Start event after run consecutive exceedances; clear after any below-threshold window."""
    active=False;count=0;events=[]
    for i,x in enumerate(scores):
        count=count+1 if np.isfinite(x) and x>threshold else 0
        if count==0: active=False
        if count>=run and not active:
            events.append(i);active=True
    return events

def split_check(frames):
    names=[set(f.session) for f in frames]
    assert all(names[i].isdisjoint(names[j]) for i in range(len(names)) for j in range(i))

def aggregate(rows):
    keys=list(rows[0]["metrics"])
    return {name:{g:{"mean_device_session_mae":float(np.mean([r["metrics"][name][g]["mae"] for r in rows])),
                     "min":float(np.min([r["metrics"][name][g]["mae"] for r in rows])),
                     "max":float(np.max([r["metrics"][name][g]["mae"] for r in rows]))}
                  for g in GASES} for name in keys}

def run(out):
    out=Path(out);out.mkdir(parents=True,exist_ok=True)
    tr=concat([simulate(f"train_{s}",0,s) for s in (11,12,13)])
    dev=concat([simulate(f"dev_{s}",0,s) for s in range(101,106)])
    test=[simulate(f"nominal_{s}",0,s) for s in range(201,206)]
    devices=(2,3,4)
    cal=[simulate(f"cal_{d}",d,300+d,n=180) for d in devices]
    holdout=[[simulate(f"test_{d}_{s}",d,400+10*d+s) for s in (1,2)] for d in devices]
    split_check([tr,dev,*test,*cal,*(x for group in holdout for x in group)])
    assert set(tr.device).isdisjoint(devices)
    p=fit_physics(tr)
    lam=min([0,.05,.2],key=lambda l:avg_mae(dev,inverse(dev,p,l)))
    penalty=min([.0,.0003,.003],key=lambda l:avg_mae(dev,state_inverse(dev,p,l)))
    model,choices=data_models(tr,dev)
    model["parametric_inverse"]=lambda f:inverse(f,p,lam)
    model["causal_state"]=lambda f:state_inverse(f,p,penalty)
    nominal=[{"session":d.session.iloc[0],"metrics":{n:metrics(d,v) for n,v in preds(d,model).items()}} for d in test]
    transfer=[]
    stress=[]
    for d,c,sessions in zip(devices,cal,holdout):
        pa=fit_physics(c,global_search=False,initial=p)
        adapted=fit_fixed_data(c,choices)
        adapted["parametric_inverse"]=lambda f,p=pa:inverse(f,p,lam)
        adapted["causal_state"]=lambda f,p=pa:state_inverse(f,p,penalty)
        for f in sessions:
            before=preds(f,model);after=preds(f,adapted)
            transfer.append({"device":d,"session":f.session.iloc[0],"metrics":
                {**{n+"_unadapted":metrics(f,v) for n,v in before.items()},
                 **{n+"_adapted":metrics(f,v) for n,v in after.items()}}})
            perturbed=paired_stress(f)
            stress.append({"device":d,"session":f.session.iloc[0],
                "baseline_mae":avg_mae(f,after["causal_state"]),
                "paired_omitted_climate_mae":avg_mae(perturbed,state_inverse(perturbed,pa,penalty))})
    # threshold pooled only on development clean sessions. Evaluate independent paired clean/drift test.
    threshold=float(np.nanquantile(reference_residuals(dev,p),.99))
    alarms=[]
    for f,s in zip(test,range(201,206)):
        bad=simulate(f"drift_{s}",0,s,drift=True)
        clean_events=onset_events(reference_residuals(f,p),threshold)
        drift_events=onset_events(reference_residuals(bad,p),threshold)
        start=len(f)//2+1
        detected=[x for x in drift_events if x>=start]
        alarms.append({"seed":s,"clean_event_count":len(clean_events),"pre_drift_event_count":sum(x<start for x in drift_events),
                      "delay":detected[0]-start if detected else None})
    # sensitivity over operating grid, singular values not just raw A
    sv=[]
    for x in np.linspace(0,1.5,7):
        for y in np.linspace(0,1.5,7):
            A=p[:,:2];J=(1+p[:,6]*(A@np.array([x,y])))[:,None]**-2*A
            sv.append(np.linalg.svd(J,compute_uv=False))
    out_json={"synthetic_only":True,"protocol":"follow-up replication; previously inspected seeds 21,31,41,42,43,51 are excluded from new evaluation",
       "dev_seeds":list(range(101,106)),"nominal_test_seeds":list(range(201,206)),"heldout_devices":list(devices),
       "tuning":{"data_models":choices,"lambda":lam,"state_penalty":penalty},"nominal":nominal,"nominal_summary":aggregate(nominal),
       "transfer":transfer,"transfer_summary":aggregate(transfer),"paired_stress":stress,
       "sensitivity":{"minimum_singular_value":float(np.min([v[-1] for v in sv])),
                      "max_condition":float(np.max([v[0]/v[-1] for v in sv]))},
       "drift":{"threshold":threshold,"event_rule":"5 consecutive rolling-mean exceedances; reset on below threshold; synchronized references required",
                "sessions":alarms,"clean_sessions_with_alarm":sum(r["clean_event_count"]>0 for r in alarms),
                "clean_events_per_1000_samples":sum(r["clean_event_count"] for r in alarms)*1000/sum(len(f) for f in test),
                "detected_sessions":sum(r["delay"] is not None for r in alarms)},
       "limitations":"Only 3 independent transfer devices, simulator same functional family; no independent real sensor data; paired stress tests a single omitted term; simulated references available each sample. Device/session ranges are descriptive, not confidence intervals."}
    (out/"replication.json").write_text(json.dumps(out_json,indent=2,allow_nan=False))
    print(json.dumps({k:out_json[k] for k in ("tuning","nominal_summary","transfer_summary","drift","sensitivity")},indent=2))
if __name__=="__main__":
    ap=argparse.ArgumentParser();ap.add_argument("--out",default="results");args=ap.parse_args();run(args.out)
