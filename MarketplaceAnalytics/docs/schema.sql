-- Концептуальная целевая структура PostgreSQL.
CREATE TABLE product(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, sku text UNIQUE NOT NULL, name text NOT NULL);
CREATE TABLE market_account(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, market text NOT NULL, account_key text NOT NULL, UNIQUE(market,account_key));
CREATE TABLE listing(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, product_id bigint NOT NULL REFERENCES product, account_id bigint NOT NULL REFERENCES market_account, external_id text NOT NULL, UNIQUE(account_id,external_id));
CREATE TABLE warehouse(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, code text UNIQUE NOT NULL);
CREATE TABLE business_operation(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, account_id bigint NOT NULL REFERENCES market_account, kind text NOT NULL, external_id text NOT NULL, UNIQUE(account_id,kind,external_id));
CREATE TABLE raw_event(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, operation_id bigint NOT NULL REFERENCES business_operation, version text NOT NULL, received_at timestamptz NOT NULL, payload jsonb NOT NULL, payload_hash text NOT NULL, UNIQUE(operation_id,version), UNIQUE(operation_id,id));
-- One active raw revision per stable external operation; update with projection switch.
CREATE TABLE active_revision(operation_id bigint PRIMARY KEY REFERENCES business_operation, event_id bigint NOT NULL, FOREIGN KEY(operation_id,event_id) REFERENCES raw_event(operation_id,id));
CREATE TABLE receipt_lot(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, product_id bigint NOT NULL REFERENCES product, warehouse_id bigint NOT NULL REFERENCES warehouse, occurred_at timestamptz NOT NULL, qty integer NOT NULL CHECK(qty>0), unit_cost bigint NOT NULL CHECK(unit_cost>=0));
CREATE TABLE sale(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, listing_id bigint NOT NULL REFERENCES listing, warehouse_id bigint NOT NULL REFERENCES warehouse, source_event_id bigint UNIQUE REFERENCES raw_event, occurred_at timestamptz NOT NULL, qty integer NOT NULL CHECK(qty>0), unit_price bigint NOT NULL CHECK(unit_price>=0));
CREATE TABLE projection_version(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, created_at timestamptz NOT NULL, status text NOT NULL CHECK(status IN ('building','active','retired','failed')));
CREATE TABLE allocation(version_id bigint REFERENCES projection_version, sale_id bigint REFERENCES sale, lot_id bigint REFERENCES receipt_lot, qty integer NOT NULL CHECK(qty>0), unit_cost bigint NOT NULL CHECK(unit_cost>=0), PRIMARY KEY(version_id,sale_id,lot_id));
CREATE TABLE return_op(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, sale_id bigint NOT NULL REFERENCES sale, source_event_id bigint UNIQUE REFERENCES raw_event, occurred_at timestamptz NOT NULL, qty integer NOT NULL CHECK(qty>0), condition text NOT NULL);
CREATE TABLE return_allocation(return_id bigint REFERENCES return_op, version_id bigint NOT NULL, sale_id bigint NOT NULL, lot_id bigint NOT NULL, qty integer NOT NULL CHECK(qty>0), PRIMARY KEY(return_id,version_id,sale_id,lot_id), FOREIGN KEY(version_id,sale_id,lot_id) REFERENCES allocation);
CREATE TABLE fin_op(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, sale_id bigint REFERENCES sale, listing_id bigint REFERENCES listing, source_event_id bigint REFERENCES raw_event, occurred_at timestamptz NOT NULL, kind text NOT NULL, amount bigint NOT NULL);
CREATE INDEX ix_lot_fifo ON receipt_lot(product_id,warehouse_id,occurred_at,id);
CREATE INDEX ix_sale_date ON sale(occurred_at,listing_id);
CREATE INDEX ix_fin_date ON fin_op(occurred_at,listing_id);
-- Active projections join imported sale/return/fin rows via active_revision.event_id.
-- Add currency, stock constraints and outbox before production.
