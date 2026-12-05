-- Детерминированный seed 1729. Дополнительные оплаченные заказы в марте.
INSERT INTO lab.fact_order
SELECT 10000+i, 1+i%2, '2026-03-01 00:00+03'::timestamptz + i*interval '1 hour', 'paid'
FROM generate_series(1,120) i;
INSERT INTO lab.fact_order_line
SELECT 10000+i,10000+i,1,1+(i+1729)%3,50 FROM generate_series(1,120) i;
