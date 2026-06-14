namespace XevInvoices.Models
{
    /// <summary>
    /// Represents the join entity defining how an invoice's total cost is split into a specific project.
    /// </summary>
    public class InvoiceAllocation
    {
        /// <summary>
        /// Gets or sets the unique identifier for the allocation record.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the foreign key linking to the associated invoice.
        /// </summary>
        public int InvoiceId { get; set; }

        /// <summary>
        /// Gets or sets the navigation property for the associated invoice.
        /// </summary>
        public Invoice Invoice { get; set; } = null!;

        /// <summary>
        /// Gets or sets the foreign key linking to the associated project.
        /// </summary>
        public int ProjectId { get; set; }

        /// <summary>
        /// Gets or sets the navigation property for the associated project.
        /// </summary>
        public Project Project { get; set; } = null!;

        /// <summary>
        /// Gets or sets the percentage share of the invoice allocated to this project, represented as a decimal fraction (e.g., 0.2500 for 25%).
        /// </summary>
        public decimal Percentage { get; set; }

        /// <summary>
        /// Gets or sets the exact monetary amount allocated to this project. 
        /// Calculated automatically based on the invoice's total amount and the allocation percentage.
        /// </summary>
        public decimal AllocatedAmount { get; set; }
    }
}