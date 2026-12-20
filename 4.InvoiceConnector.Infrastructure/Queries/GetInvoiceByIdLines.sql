SELECT l.INVOICE_ID  AS InvoiceId,
       l.DESCRIPTION AS Description,
       l.QUANTITY    AS Quantity,
       l.UNIT_PRICE  AS UnitPrice,
       l.VAT_RATE    AS VatRate
FROM INVOICE_LINES l
WHERE l.INVOICE_ID = @invoiceId
ORDER BY l.LINE_ID
