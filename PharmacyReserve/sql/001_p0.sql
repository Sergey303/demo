CREATE TABLE IF NOT EXISTS pharmacy (id text PRIMARY KEY);
CREATE TABLE IF NOT EXISTS product (id text PRIMARY KEY);
CREATE TABLE IF NOT EXISTS stock (
    pharmacy_id text REFERENCES pharmacy, product_id text REFERENCES product,
    on_hand integer NOT NULL CHECK (on_hand BETWEEN 0 AND 1000000),
    held integer NOT NULL CHECK (held BETWEEN 0 AND on_hand),
    unit_price numeric(12,2) NOT NULL CHECK (unit_price >= 0), version bigint NOT NULL DEFAULT 0,
    PRIMARY KEY(pharmacy_id, product_id)
);
CREATE TABLE IF NOT EXISTS reservation (
    id uuid PRIMARY KEY, principal text NOT NULL, pharmacy_id text NOT NULL REFERENCES pharmacy,
    status text NOT NULL CHECK (status IN ('PENDING','CONFIRMED','REJECTED','CANCELLED','EXPIRED','COLLECTED')),
    created_at timestamptz NOT NULL, confirmed_at timestamptz, expires_at timestamptz,
    terminal_at timestamptz, version integer NOT NULL CHECK (version > 0),
    reason text, pending_action text CHECK (pending_action IS NULL), UNIQUE(id, pharmacy_id),
    CHECK ((confirmed_at IS NULL) = (expires_at IS NULL)),
    CHECK (expires_at > confirmed_at),
    CHECK ((status IN ('REJECTED','CANCELLED','EXPIRED','COLLECTED')) = (terminal_at IS NOT NULL)),
    CHECK ((status IN ('CONFIRMED','CANCELLED','EXPIRED','COLLECTED')) = (confirmed_at IS NOT NULL)),
    CHECK ((status='REJECTED') = (reason IS NOT NULL))
);
CREATE INDEX IF NOT EXISTS reservation_expiry ON reservation(expires_at,id) WHERE status='CONFIRMED';
CREATE INDEX IF NOT EXISTS reservation_pending ON reservation(created_at,id) WHERE status='PENDING';
CREATE TABLE IF NOT EXISTS reservation_line (
    reservation_id uuid REFERENCES reservation, product_id text REFERENCES product,
    qty integer NOT NULL CHECK (qty BETWEEN 1 AND 100), price_snapshot numeric(12,2) CHECK (price_snapshot >= 0),
    PRIMARY KEY(reservation_id, product_id)
);
CREATE TABLE IF NOT EXISTS allocation (
    reservation_id uuid NOT NULL, pharmacy_id text NOT NULL, product_id text NOT NULL,
    qty integer NOT NULL CHECK (qty BETWEEN 1 AND 100), unit_price numeric(12,2) NOT NULL CHECK (unit_price >= 0),
    lifecycle text NOT NULL CHECK (lifecycle IN ('ACTIVE','RELEASED','COLLECTED')),
    PRIMARY KEY(reservation_id, product_id),
    FOREIGN KEY(reservation_id, pharmacy_id) REFERENCES reservation(id,pharmacy_id),
    FOREIGN KEY(reservation_id, product_id) REFERENCES reservation_line,
    FOREIGN KEY(pharmacy_id, product_id) REFERENCES stock
);
CREATE INDEX IF NOT EXISTS allocation_active ON allocation(pharmacy_id,product_id) WHERE lifecycle='ACTIVE';
CREATE TABLE IF NOT EXISTS idempotency_record (
    principal text, key text, reservation_id uuid NOT NULL UNIQUE REFERENCES reservation,
    payload text NOT NULL, http_status integer NOT NULL CHECK (http_status IN (201,202,409)),
    response text NOT NULL, location text NOT NULL, correlation_id uuid NOT NULL,
    PRIMARY KEY(principal,key)
);
CREATE TABLE IF NOT EXISTS processed_event (
    event_id uuid PRIMARY KEY, reservation_id uuid NOT NULL UNIQUE REFERENCES reservation,
    principal text NOT NULL, expected_version integer NOT NULL, response text NOT NULL, correlation_id uuid NOT NULL
);
CREATE TABLE IF NOT EXISTS pending_job (
    reservation_id uuid PRIMARY KEY REFERENCES reservation, correlation_id uuid NOT NULL,
    next_due timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE IF NOT EXISTS audit (
    audit_id uuid PRIMARY KEY, reservation_id uuid NOT NULL REFERENCES reservation,
    correlation_id uuid NOT NULL, event_id uuid NOT NULL, timestamp timestamptz NOT NULL, outcome text NOT NULL
);
CREATE INDEX IF NOT EXISTS audit_reservation ON audit(reservation_id,timestamp);
CREATE TABLE IF NOT EXISTS test_control (
    singleton boolean PRIMARY KEY DEFAULT true CHECK (singleton),
    clock timestamptz NOT NULL, adapter text NOT NULL, point text, mode text, aggregate_id uuid, hit boolean NOT NULL DEFAULT false
);
