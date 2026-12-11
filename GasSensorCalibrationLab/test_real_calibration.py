import numpy as np
import pandas as pd
from real_calibration import correction, prefix, START, score
def test_ridge_normal_equations():
    rng=np.random.default_rng(7); X=rng.normal(size=(5,8));y=rng.normal(size=(5,2));b=rng.normal(size=(8,2));lam=2.
    got=correction(X,y,b,"ridge",lam)
    want=b+np.linalg.solve(X.T@X+lam*np.eye(8),X.T@(y-X@b))
    np.testing.assert_allclose(got,want,atol=1e-10)
def test_tsvd_underdetermined():
    X=np.array([[1.,0.,0.],[0.,2.,0.]]);b=np.zeros((3,2));y=np.ones((2,2))
    q=correction(X,y,b,"tsvd",1)
    np.testing.assert_allclose(q[0],0);np.testing.assert_allclose(q[1],.5);np.testing.assert_allclose(q[2],0)
def test_offset_only():
    X=np.c_[np.ones(2),[1.,2.]]; b=np.ones((2,2));y=X@b+3
    got=correction(X,y,b,"offset");np.testing.assert_allclose(got[1],b[1]);np.testing.assert_allclose(X@got,y)
def test_prefix_excludes_boundary():
    f=pd.DataFrame(index=pd.date_range(START,periods=4,freq="30min"))
    assert len(prefix(f,1))==2
def test_nonnegative_prediction_policy():
    assert score(np.ones((2,2)),-np.ones((2,2)))["NO2"]["mae"]==1
