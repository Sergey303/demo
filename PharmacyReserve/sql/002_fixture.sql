INSERT INTO pharmacy VALUES ('P1'),('P2') ON CONFLICT DO NOTHING;
INSERT INTO product VALUES ('A'),('B'),('C') ON CONFLICT DO NOTHING;
INSERT INTO stock(pharmacy_id,product_id,on_hand,held,unit_price)
VALUES ('P1','A',5,0,10),('P1','B',3,0,20),('P1','C',0,0,30),('P2','A',1,0,11)
ON CONFLICT DO NOTHING;
INSERT INTO test_control(clock,adapter) VALUES ('2030-01-01 00:00:00+00','READY') ON CONFLICT DO NOTHING;
