-- Each statement must return zero rows in the P0 database.
WITH a AS (
    SELECT pharmacy_id,product_id,sum(qty) AS qty
    FROM allocation WHERE lifecycle='ACTIVE' GROUP BY pharmacy_id,product_id
)
SELECT s.pharmacy_id,s.product_id,s.on_hand,s.held,coalesce(a.qty,0) AS active_qty
FROM stock s LEFT JOIN a USING(pharmacy_id,product_id)
WHERE s.on_hand<0 OR s.held<0 OR s.held>s.on_hand OR s.held<>coalesce(a.qty,0);

SELECT r.id,r.status,l.product_id,a.lifecycle
FROM reservation r JOIN reservation_line l ON l.reservation_id=r.id
LEFT JOIN allocation a ON (a.reservation_id,a.product_id)=(l.reservation_id,l.product_id)
WHERE (r.status='CONFIRMED' AND a.lifecycle IS DISTINCT FROM 'ACTIVE')
   OR (r.status IN ('EXPIRED','CANCELLED') AND a.lifecycle IS DISTINCT FROM 'RELEASED')
   OR (r.status='COLLECTED' AND a.lifecycle IS DISTINCT FROM 'COLLECTED')
   OR (r.status IN ('PENDING','REJECTED') AND (a.reservation_id IS NOT NULL OR l.price_snapshot IS NOT NULL))
   OR (a.reservation_id IS NOT NULL AND (l.qty<>a.qty OR l.price_snapshot IS DISTINCT FROM a.unit_price));

SELECT r.id,r.status
FROM reservation r
LEFT JOIN pending_job j ON j.reservation_id=r.id
LEFT JOIN idempotency_record k ON k.reservation_id=r.id
LEFT JOIN processed_event e ON e.reservation_id=r.id
WHERE (r.status='PENDING') <> (j.reservation_id IS NOT NULL)
   OR (r.status='COLLECTED') <> (e.reservation_id IS NOT NULL)
   OR k.reservation_id IS NULL;

-- A committed reservation has lines and precisely the expected audit history.
WITH line_counts AS (
    SELECT reservation_id, count(*) AS qty FROM reservation_line GROUP BY reservation_id
), history AS (
    SELECT reservation_id, count(*) AS qty,
           count(*) FILTER (WHERE outcome IN ('REJECTED','CANCELLED','EXPIRED','COLLECTED')) AS finals
    FROM audit GROUP BY reservation_id
)
SELECT r.id,r.status,r.version
FROM reservation r LEFT JOIN line_counts l ON l.reservation_id=r.id
LEFT JOIN history h ON h.reservation_id=r.id
WHERE coalesce(l.qty,0) NOT BETWEEN 1 AND 20
   OR h.qty IS DISTINCT FROM r.version::bigint
   OR h.finals IS DISTINCT FROM
      CASE WHEN r.status IN ('REJECTED','CANCELLED','EXPIRED','COLLECTED') THEN 1::bigint ELSE 0::bigint END;

SELECT r.id
FROM reservation r
JOIN idempotency_record k ON k.reservation_id=r.id
LEFT JOIN pending_job j ON j.reservation_id=r.id
LEFT JOIN processed_event e ON e.reservation_id=r.id
WHERE k.principal<>r.principal
   OR (j.reservation_id IS NOT NULL AND j.correlation_id<>k.correlation_id)
   OR (e.reservation_id IS NOT NULL AND NOT EXISTS (
       SELECT 1 FROM audit a WHERE a.reservation_id=r.id
       AND a.outcome='COLLECTED' AND a.event_id=e.event_id AND a.correlation_id=e.correlation_id
   ));
