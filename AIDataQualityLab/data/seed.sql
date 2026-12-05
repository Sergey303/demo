INSERT INTO lab.dim_date SELECT d::date FROM generate_series('2026-01-05'::timestamp,'2026-02-01'::timestamp,'1 day') d;
INSERT INTO lab.dim_store VALUES (1,'Север'),(2,'Юг');
INSERT INTO lab.dim_product VALUES (1,'Чай','Напитки',30),(2,'Кофе','Напитки',60),(3,'Кружка','Посуда',NULL),(4,'Блюдце','Посуда',20);
INSERT INTO lab.promo VALUES (1,1,'2026-01-12 00:00+03','2026-01-19 00:00+03');
INSERT INTO lab.fact_order VALUES
 (1,1,'2026-01-04 21:00+00','paid'),(2,2,'2026-01-10 12:00+03','paid'),
 (3,1,'2026-01-12 00:00+03','paid'),(4,1,'2026-01-13 12:00+03','cancelled'),
 (5,2,'2026-01-19 00:00+03','paid'),(6,1,'2026-02-02 00:00+03','paid');
INSERT INTO lab.fact_order_line VALUES
 (1,1,1,2,50),(2,1,2,1,100),(3,2,3,1,80),(4,3,1,1,50),
 (5,3,4,2,40),(6,4,1,9,50),(7,5,1,3,50),(8,6,2,2,100);
INSERT INTO lab.fact_return_line VALUES
 (1,1,'2026-01-06 12:00+03',20,true),(2,1,'2026-01-12 12:00+03',30,true),
 (3,2,'2026-01-13 12:00+03',100,false),(4,6,'2026-01-14 12:00+03',50,true),
 (5,7,'2026-02-03 12:00+03',50,true);
INSERT INTO lab.dirty_import VALUES (1,15),(1,15),(2,NULL),(3,0),(NULL,7);
