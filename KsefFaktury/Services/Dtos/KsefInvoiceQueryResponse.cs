namespace KsefFaktury.Services.Dtos
{
    /// <summary>
    /// DTO representing the high-level response from KSeF invoice query endpoint.
    /// </summary>
    public class KsefInvoiceQueryResponse
    {
        public DateTime Timestamp { get; set; }
        public int NumberOfElements { get; set; }
        public List<KsefInvoiceHeaderDto> InvoiceHeaderList { get; set; } = new();
    }

    /// <summary>
    /// DTO representing basic invoice data returned during synchronization header list.
    /// </summary>
    public class KsefInvoiceHeaderDto
    {
        /// <summary>
        /// The official, unique KSeF identification number (used as ExternalId in our DB).
        /// </summary>
        public string KsefInvoiceNumber { get; set; } = string.Empty;

        /// <summary>
        /// The original invoice number issued by the seller.
        /// </summary>
        public string InvoiceReferenceNumber { get; set; } = string.Empty;

        /// <summary>
        /// Total gross amount of the invoice.
        /// </summary>
        public decimal GrossAmount { get; set; }

        public DateTime InvoicingDate { get; set; }
    }
}