namespace KsefFaktury.Models
{
    /// <summary>
    /// Represents an invoice fetched from the external XEV API.
    /// </summary>
    public class Invoice
    {
        /// <summary>
        /// Gets or sets the unique internal database identifier for the invoice.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier from the external XEV system. 
        /// Used to prevent duplicate processing and redundant API downloads.
        /// </summary>
        public string ExternalId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the official document number of the invoice.
        /// </summary>
        public string InvoiceNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the total monetary amount of the invoice.
        /// </summary>
        public decimal TotalAmount { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the invoice was issued.
        /// </summary>
        public DateTime IssueDate { get; set; }

        /// <summary>
        /// Gets or sets the collection of project allocations among which this invoice's cost is split.
        /// </summary>
        public ICollection<InvoiceAllocation> Allocations { get; set; } = new List<InvoiceAllocation>();

        /// <summary>
        /// Determines whether the invoice is currently active and should be considered in calculations and reports.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }
}