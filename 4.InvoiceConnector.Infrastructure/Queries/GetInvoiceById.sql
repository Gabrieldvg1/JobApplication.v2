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
WHERE i.INVOICE_ID = @invoiceId
