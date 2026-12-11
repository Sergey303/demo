import numpy as np
import pandas as pd
import pytest
from calibration import *
def test_deterministic():
    pd.testing.assert_frame_equal(simulate("a",0,1),simulate("a",0,1))
def test_known_inverse_and_causality():
    d=simulate("a",0,1,n=80); c=d[GASES].to_numpy()/100;t,h=climate(d.temp_C,d.RH_pct)
    d[Y]=np.column_stack([forward(c,t,h,p) for p in BASE])
    pred=inverse(d,BASE,0)
    np.testing.assert_allclose(pred,truth(d),atol=1e-7)
    np.testing.assert_allclose(inverse(d.iloc[:40],BASE,.05),inverse(d,BASE,.05)[:40])
def test_invalid():
    d=simulate("a",0,1,n=40);d.loc[3,"RH_pct"]=np.nan
    with pytest.raises(ValueError): inverse(d,BASE)
def test_roundtrip(tmp_path):
    f=tmp_path/"model.json";save_model(f,BASE,.05);p,lam=load_model(f)
    np.testing.assert_array_equal(p,BASE); assert lam==.05
def test_reference_not_needed():
    d=simulate("a",0,1,n=40)
    np.testing.assert_allclose(inverse(d,BASE),inverse(d.drop(columns=GASES),BASE))
def test_session_isolation():
    a=simulate("a",0,1,n=40); b=simulate("b",0,2,n=40)
    np.testing.assert_allclose(inverse(pd.concat([a,b]),BASE),np.vstack([inverse(a,BASE),inverse(b,BASE)]))
def test_drift_injection():
    a=simulate("a",0,11);b=simulate("b",0,11,drift=True)
    np.testing.assert_array_equal(a[Y].iloc[:180],b[Y].iloc[:180])
    assert np.abs(a[Y].iloc[-50:].to_numpy()-b[Y].iloc[-50:].to_numpy()).mean()>.03
