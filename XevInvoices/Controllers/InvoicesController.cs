using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using XevInvoices.Data;
using XevInvoices.Models;
using XevInvoices.Services;

namespace XevInvoices.Controllers
{
    public class InvoicesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly KsefClient _ksefClient;

        public InvoicesController(AppDbContext context, KsefClient ksefClient)
        {
            _context = context;
            _ksefClient = ksefClient;
        }

        // GET: /Invoices/
        [HttpGet]
        public async Task<IActionResult> Index(string searchTerm, bool isActive = true)
        {
            ViewBag.SearchTerm = searchTerm;
            ViewBag.IsActive = isActive;

            var query = _context.Invoices
                .Include(i => i.Allocations)
                .Where(i => i.IsActive == isActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(i =>
                    i.InvoiceNumber.Contains(searchTerm) ||
                    i.ExternalId.Contains(searchTerm));
            }

            var invoices = await query.OrderByDescending(i => i.IssueDate).ToListAsync();
            return View(invoices);
        }

        // POST: /Invoices/Sync ---
        [HttpPost]
        public async Task<IActionResult> Sync()
        {
            var fetchedInvoices = await _ksefClient.FetchInvoicesAsync("dummy-token", DateTime.Now.AddDays(-7));
            int addedCount = 0;

            foreach (var dto in fetchedInvoices)
            {
                bool exists = await _context.Invoices.AnyAsync(i => i.ExternalId == dto.KsefInvoiceNumber);

                if (!exists)
                {
                    var newInvoice = new Invoice
                    {
                        ExternalId = dto.KsefInvoiceNumber,
                        InvoiceNumber = dto.InvoiceReferenceNumber,
                        TotalAmount = dto.GrossAmount,
                        IssueDate = dto.InvoicingDate,
                        IsActive = true
                    };

                    _context.Invoices.Add(newInvoice);
                    addedCount++;
                }
            }

            if (addedCount > 0)
            {
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Pomyślnie zsynchronizowano i dodano {addedCount} nowych faktur z KSeF.";
            }
            else
            {
                TempData["InfoMessage"] = "Brak nowych faktur do pobrania. Wszystkie są już w bazie.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /Invoices/BulkDeactivate
        [HttpPost]
        public async Task<IActionResult> BulkDeactivate(List<int> selectedInvoiceIds, bool returnToActive = true)
        {
            if (selectedInvoiceIds != null && selectedInvoiceIds.Any())
            {
                var invoicesToUpdate = await _context.Invoices
                    .Where(i => selectedInvoiceIds.Contains(i.Id))
                    .ToListAsync();

                foreach (var invoice in invoicesToUpdate)
                {
                    invoice.IsActive = false;
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Zdezaktywowano pomyślnie {invoicesToUpdate.Count} faktur(y).";
            }
            else
            {
                TempData["InfoMessage"] = "Nie wybrano żadnych faktur do dezaktywacji.";
            }

            return RedirectToAction(nameof(Index), new { isActive = returnToActive });
        }

        // POST: /Invoices/ToggleStatus
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id, bool makeActive)
        {
            var invoice = await _context.Invoices.FindAsync(id);
            if (invoice != null)
            {
                invoice.IsActive = makeActive;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = makeActive ? "Faktura została przywrócona." : "Faktura została zdezaktywowana.";
            }

            return RedirectToAction(nameof(Index), new { isActive = !makeActive });
        }

        // GET: /Invoices/Allocate/5
        [HttpGet]
        public async Task<IActionResult> Allocate(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Allocations)
                .ThenInclude(a => a.Project)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null) return NotFound();

            ViewBag.Projects = await _context.Projects.ToListAsync();

            return View(invoice);
        }

        // POST: /Invoices/AddAllocation ---
        [HttpPost]
        public async Task<IActionResult> AddAllocation(int invoiceId, int projectId, decimal percentage)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Allocations)
                .FirstOrDefaultAsync(i => i.Id == invoiceId);

            if (invoice == null) return NotFound();

            decimal newPercentageFraction = percentage / 100m;
            decimal currentTotalFraction = invoice.Allocations.Sum(a => a.Percentage);

            if (currentTotalFraction + newPercentageFraction > 1.0m)
            {
                TempData["ErrorMessage"] = "Błąd: Suma udziałów przekroczyłaby 100%!";
                return RedirectToAction(nameof(Allocate), new { id = invoiceId });
            }

            var allocation = new InvoiceAllocation
            {
                InvoiceId = invoiceId,
                ProjectId = projectId,
                Percentage = newPercentageFraction,
                AllocatedAmount = invoice.TotalAmount * newPercentageFraction
            };

            _context.InvoiceAllocations.Add(allocation);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Pomyślnie przypisano część kosztów do projektu.";
            return RedirectToAction(nameof(Allocate), new { id = invoiceId });
        }
    }
}