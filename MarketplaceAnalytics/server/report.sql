-- Факты FIFO вычисляются по полной хронологии до конца периода.
-- Период применяется после расчёта COGS. Все суммы в копейках.
WITH selected AS (
 SELECT * FROM sale_facts WHERE date BETWEEN :from AND :to
), dimensions AS (
 SELECT 'total' AS dimension, 'Всего' AS key, * FROM selected
 UNION ALL SELECT 'product',product,* FROM selected
 UNION ALL SELECT 'market',market,* FROM selected
)
SELECT dimension,key,SUM(qty) AS qty,SUM(revenue) AS revenue,SUM(cogs) AS cogs,
 SUM(commission) AS commission,SUM(logistics) AS logistics,SUM(advertising) AS advertising,
 SUM(commission+logistics+advertising) AS expenses,
 SUM(revenue-cogs-commission-logistics-advertising) AS profit
FROM dimensions GROUP BY dimension,key ORDER BY dimension,key;
