namespace Chift.Exercise.Shared.Models
{
	public class LegacyInvoiceLineWriteModel
    {
        public string Description { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal VatRate { get; set; }
    }
}
