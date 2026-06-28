namespace KsefFaktury.Models
{
    /// <summary>
    /// Represents a business project or cost center to which invoice expenses can be allocated.
    /// </summary>
    public class Project
    {
        /// <summary>
        /// Gets or sets the unique identifier for the project.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the project.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets an optional description giving more details about the project's scope.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Determines whether the project is currently active and should be considered in invoice allocations and reports.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets the collection of invoice allocations associated with this project.
        /// </summary>
        public ICollection<InvoiceAllocation> Allocations { get; set; } = new List<InvoiceAllocation>();
    }
}