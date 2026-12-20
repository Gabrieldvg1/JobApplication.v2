-- Schema for the legacy accounting database (SQLite-compatible).
-- Deliberately NOT seeded with data: run this once to create an empty database,
-- then use the CreateInvoice path (via the queue messages, or your own test code)
-- to populate it. You're encouraged to also write a few rows directly if useful
-- for testing reads in isolation - just don't rely on data that isn't either
-- created this way or via CreateInvoice.

CREATE TABLE IF NOT EXISTS CUSTOMERS (
    CUSTOMER_ID     INTEGER PRIMARY KEY AUTOINCREMENT,
    CUSTOMER_CODE   TEXT NOT NULL,
    CUSTOMER_NAME   TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS INVOICES (
    INVOICE_ID      INTEGER PRIMARY KEY AUTOINCREMENT,
    INVOICE_NUMBER  TEXT NOT NULL,
    CUSTOMER_ID     INTEGER NULL REFERENCES CUSTOMERS(CUSTOMER_ID),
    INVOICE_DATE    DATETIME NOT NULL,
    STATUS          TEXT NOT NULL,         -- 'DRAFT', 'POSTED', 'CANCELLED'
    TOTAL_EXCL_TAX  DECIMAL(18,2) NOT NULL,
    TOTAL_INCL_TAX  DECIMAL(18,2) NOT NULL
);

CREATE TABLE IF NOT EXISTS INVOICE_LINES (
    LINE_ID         INTEGER PRIMARY KEY AUTOINCREMENT,
    INVOICE_ID      INTEGER NOT NULL REFERENCES INVOICES(INVOICE_ID),
    DESCRIPTION     TEXT NOT NULL,
    QUANTITY        DECIMAL(18,4) NOT NULL,
    UNIT_PRICE      DECIMAL(18,2) NOT NULL,
    VAT_RATE        DECIMAL(5,2) NOT NULL
);
