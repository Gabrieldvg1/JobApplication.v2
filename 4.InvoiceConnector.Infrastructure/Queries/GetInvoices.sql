SELECT i.INVOICE_ID     AS Id,
       i.INVOICE_NUMBER AS Number,
       i.INVOICE_DATE   AS Date,
       i.STATUS         AS Status,
       i.TOTAL_EXCL_TAX AS TotalExclTax,
       i.TOTAL_INCL_TAX AS TotalInclTax,
       c.CUSTOMER_ID    AS CustomerId,
       c.CUSTOMER_CODE  AS CustomerCode,
       c.CUSTOMER_NAME  AS CustomerName
FROM INVOICES i
LEFT JOIN CUSTOMERS c ON c.CUSTOMER_ID = i.CUSTOMER_ID
WHERE (@from   IS NULL OR i.INVOICE_DATE >= @from)
  AND (@before IS NULL OR i.INVOICE_DATE <  @before)
  AND (@status IS NULL OR i.STATUS = @status)
ORDER BY i.INVOICE_DATE, i.INVOICE_ID
