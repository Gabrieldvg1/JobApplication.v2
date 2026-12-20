using System;
using System.Collections.Generic;

namespace Chift.Exercise.Shared.Models
{
    public class LegacyInvoiceWriteModel
    {
        public int? CustomerId { get; set; }
        public DateTime InvoiceDate { get; set; }
        public List<LegacyInvoiceLineWriteModel> Lines { get; set; } = new List<LegacyInvoiceLineWriteModel>();
    }
}
