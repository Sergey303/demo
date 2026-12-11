import numpy as np
from calibration import BASE, simulate, GASES, Y
from protocol import state_inverse, paired_stress, onset_events
def test_state_prefix_causal():
    d=simulate("x",0,113,n=40)
    p=state_inverse(d,BASE,.0003)
    np.testing.assert_allclose(state_inverse(d.iloc[:20].drop(columns=GASES),BASE,.0003),p[:20],atol=1e-8)
def test_stress_is_paired():
    d=simulate("x",0,113,n=40);p=paired_stress(d)
    np.testing.assert_array_equal(d[GASES],p[GASES]);np.testing.assert_array_equal(d.temp_C,p.temp_C)
    assert np.any(d[Y].to_numpy()!=p[Y].to_numpy())
def test_event_rule():
    assert onset_events([0,2,2,2,0,2,2,2,2,2,2,0,2,2,2,2,2],1)==[9,16]
