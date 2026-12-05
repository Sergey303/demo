CREATE ROLE ai_dq_reader LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT NOREPLICATION NOBYPASSRLS;
REVOKE CONNECT, TEMPORARY ON DATABASE ai_dq_lab FROM PUBLIC;
GRANT CONNECT ON DATABASE ai_dq_lab TO ai_dq_reader;
REVOKE ALL ON SCHEMA public FROM PUBLIC;
CREATE SCHEMA lab;
CREATE SCHEMA report;
GRANT USAGE ON SCHEMA report TO ai_dq_reader;
CREATE TABLE lab.dim_date(day date PRIMARY KEY);
CREATE TABLE lab.dim_store(id int PRIMARY KEY, name text NOT NULL UNIQUE);
CREATE TABLE lab.dim_product(id int PRIMARY KEY, name text NOT NULL UNIQUE, category text NOT NULL, cost numeric(12,2));
CREATE TABLE lab.promo(id int PRIMARY KEY, product_id int NOT NULL REFERENCES lab.dim_product, starts timestamptz NOT NULL, ends timestamptz NOT NULL, CHECK(starts < ends));
CREATE TABLE lab.fact_order(id int PRIMARY KEY, store_id int NOT NULL REFERENCES lab.dim_store, ordered_at timestamptz NOT NULL, status text NOT NULL CHECK(status IN ('paid','cancelled')));
CREATE TABLE lab.fact_order_line(id int PRIMARY KEY, order_id int NOT NULL REFERENCES lab.fact_order, product_id int NOT NULL REFERENCES lab.dim_product, qty int NOT NULL CHECK(qty > 0), price numeric(12,2) NOT NULL CHECK(price >= 0));
CREATE TABLE lab.fact_return_line(id int PRIMARY KEY, line_id int NOT NULL REFERENCES lab.fact_order_line, returned_at timestamptz NOT NULL, amount numeric(12,2) NOT NULL CHECK(amount > 0), confirmed boolean NOT NULL);
CREATE TABLE lab.dirty_import(source_key int, amount numeric(12,2));
CREATE VIEW report.sales AS
SELECT o.id AS order_id, l.id AS line_id, s.name AS store, p.name AS product, p.category,
       (o.ordered_at AT TIME ZONE 'Europe/Moscow')::date AS sale_day,
       l.qty, l.qty*l.price AS gross, l.qty*l.price-coalesce(r.refund,0) AS net,
       l.qty*(l.price-p.cost) AS margin
FROM lab.fact_order o JOIN lab.fact_order_line l ON l.order_id=o.id
JOIN lab.dim_store s ON s.id=o.store_id JOIN lab.dim_product p ON p.id=l.product_id
LEFT JOIN (SELECT line_id, sum(amount) AS refund FROM lab.fact_return_line WHERE confirmed GROUP BY line_id) r ON r.line_id=l.id
WHERE o.status='paid';
CREATE VIEW report.refunds AS
SELECT r.id AS return_id, r.line_id, s.store, s.product, s.sale_day,
       (r.returned_at AT TIME ZONE 'Europe/Moscow')::date AS return_day, r.amount
FROM lab.fact_return_line r JOIN report.sales s ON s.line_id=r.line_id WHERE r.confirmed;
CREATE VIEW report.orders AS
SELECT o.id AS order_id, s.name AS store, (o.ordered_at AT TIME ZONE 'Europe/Moscow')::date AS sale_day, o.status
FROM lab.fact_order o JOIN lab.dim_store s ON s.id=o.store_id;
CREATE VIEW report.dirty_import AS SELECT source_key, amount FROM lab.dirty_import;
CREATE VIEW report.promotion AS
SELECT p.name AS product, (a.starts AT TIME ZONE 'Europe/Moscow')::date AS start_day,
       (a.ends AT TIME ZONE 'Europe/Moscow')::date AS end_day
FROM lab.promo a JOIN lab.dim_product p ON p.id=a.product_id;
CREATE VIEW report.weekly AS
WITH totals AS (
  SELECT date_trunc('week',d.day::timestamp)::date AS week_start, coalesce(sum(s.gross),0) AS gross
  FROM lab.dim_date d LEFT JOIN report.sales s ON s.sale_day=d.day GROUP BY 1
), previous AS (
  SELECT *, lag(gross) OVER (ORDER BY week_start) AS previous_gross FROM totals
)
SELECT *, round((gross-previous_gross)/nullif(previous_gross,0)*100,2) AS growth_pct FROM previous;
GRANT SELECT ON ALL TABLES IN SCHEMA report TO ai_dq_reader;
ALTER ROLE ai_dq_reader SET default_transaction_read_only = on;
