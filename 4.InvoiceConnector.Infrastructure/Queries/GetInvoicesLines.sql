SELECT l.INVOICE_ID  AS InvoiceId,
       l.DESCRIPTION AS Description,
       l.QUANTITY    AS Quantity,
       l.UNIT_PRICE  AS UnitPrice,
       l.VAT_RATE    AS VatRate
FROM INVOICE_LINES l
JOIN INVOICES i ON i.INVOICE_ID = l.INVOICE_ID
WHERE (@from   IS NULL OR i.INVOICE_DATE >= @from)
  AND (@before IS NULL OR i.INVOICE_DATE <  @before)
  AND (@status IS NULL OR i.STATUS = @status)
ORDER BY l.LINE_ID
