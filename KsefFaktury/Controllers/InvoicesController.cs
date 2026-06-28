using KsefFaktury.Data;
using KsefFaktury.Models;
using KsefFaktury.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Xml;
using System.Xml.Xsl;

namespace KsefFaktury.Controllers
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

        // POST: /Invoices/DeleteAllocation
        [HttpPost]
        public async Task<IActionResult> DeleteAllocation(int allocationId)
        {
            var allocation = await _context.InvoiceAllocations.FindAsync(allocationId);

            if (allocation != null)
            {
                int invoiceId = allocation.InvoiceId;

                _context.InvoiceAllocations.Remove(allocation);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Usunięto przypisanie. Środki wróciły do puli faktury.";
                return RedirectToAction(nameof(Allocate), new { id = invoiceId });
            }

            TempData["ErrorMessage"] = "Nie odnaleziono takiego przypisania w bazie.";
            return RedirectToAction(nameof(Index));
        }
        // GET: /Invoices/Visualize/5
        [HttpGet]
        public async Task<IActionResult> Visualize(int id)
        {
            var invoice = await _context.Invoices.FindAsync(id);
            if (invoice == null) return NotFound();

            decimal brutto = invoice.TotalAmount;
            decimal netto = Math.Round(brutto / 1.23m, 2);

            string strNetto = netto.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            string strBrutto = brutto.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            string dataWyst = invoice.IssueDate.ToString("yyyy-MM-dd");

            string nipWystawcy = new string(invoice.ExternalId.Where(char.IsDigit).Take(10).ToArray()).PadRight(10, '0');

            string surowyXmlZKsef = $@"<?xml version=""1.0"" encoding=""utf-8""?>
            <Faktura>
                <NumerKSeF>{invoice.ExternalId}</NumerKSeF>
                <Fa>
                    <P_1>{dataWyst}</P_1>
                    <P_2>{invoice.InvoiceNumber}</P_2>
                    <P_15>{strBrutto}</P_15>
                </Fa>
                <Podmiot1>
                    <DaneIdentyfikacyjne>
                        <Nazwa>Wystawca dokumentu {invoice.InvoiceNumber}</Nazwa>
                        <NIP>{nipWystawcy}</NIP>
                    </DaneIdentyfikacyjne>
                </Podmiot1>
                <Podmiot2>
                    <DaneIdentyfikacyjne>
                        <Nazwa>Twoja Firma Przedsiębiorstwo Sp. z o.o.</Nazwa>
                        <NIP>9662104321</NIP>
                    </DaneIdentyfikacyjne>
                </Podmiot2>
                <FaWiersz>
                    <P_7>Przedmiot transakcji wg ref. KSeF {invoice.ExternalId}</P_7>
                    <P_8B>1</P_8B>
                    <P_9A>{strNetto}</P_9A>
                    <P_11>{strNetto}</P_11>
                </FaWiersz>
            </Faktura>";

            string arkuszXslt = """
            <?xml version="1.0" encoding="utf-8"?>
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
              <xsl:output method="html" encoding="utf-8" indent="yes"/>
              <xsl:template match="/">
                <html>
                  <head>
                    <title>Wizualizacja Faktury KSeF</title>
                    <style>
                      body { font-family: Arial, sans-serif; margin: 30px; background-color: #f4f6f9; color: #333; }
                      .invoice-box { max-width: 800px; margin: auto; padding: 30px; border: 1px solid #eee; box-shadow: 0 0 10px rgba(0, 0, 0, .15); background-color: #fff; }
                      .header { display: flex; justify-content: space-between; border-bottom: 2px solid #0d6efd; padding-bottom: 10px; margin-bottom: 20px; }
                      .header h1 { color: #0d6efd; margin: 0; font-size: 24px; }
                      .details { margin-bottom: 20px; }
                      .parties { display: flex; justify-content: space-between; margin-bottom: 30px; }
                      .party-box { width: 45%; background: #f8f9fa; padding: 15px; border-radius: 5px; }
                      .party-box h3 { margin-top: 0; color: #0d6efd; font-size: 16px; border-bottom: 1px solid #ddd; padding-bottom: 5px; }
                      table { width: 100%; border-collapse: collapse; margin-top: 20px; }
                      table th { background-color: #0d6efd; color: white; padding: 10px; text-align: left; }
                      table td { padding: 10px; border-bottom: 1px solid #ddd; }
                      .total { text-align: right; margin-top: 30px; font-size: 20px; font-weight: bold; color: #198754; }
                      .gov-stamp { text-align: center; margin-top: 40px; font-size: 11px; color: #777; border-top: 1px dashed #ccc; padding-top: 10px; }
                    </style>
                  </head>
                  <body>
                    <div class="invoice-box">
                      <div class="header">
                        <h1>FAKTURA VAT (KSeF)</h1>
                        <div><strong>Numer: </strong> <xsl:value-of select="//P_2"/></div>
                      </div>
                      <div class="details">
                        <div><strong>Data wystawienia: </strong> <xsl:value-of select="//P_1"/></div>
                        <div><strong>Numer KSeF: </strong> <xsl:value-of select="//NumerKSeF"/></div>
                      </div>
                      <div class="parties">
                        <div class="party-box">
                          <h3>SPRZEDAWCA</h3>
                          <div><strong><xsl:value-of select="//Podmiot1/DaneIdentyfikacyjne/Nazwa"/></strong></div>
                          <div>NIP: <xsl:value-of select="//Podmiot1/DaneIdentyfikacyjne/NIP"/></div>
                        </div>
                        <div class="party-box">
                          <h3>NABYWCA</h3>
                          <div><strong><xsl:value-of select="//Podmiot2/DaneIdentyfikacyjne/Nazwa"/></strong></div>
                          <div>NIP: <xsl:value-of select="//Podmiot2/DaneIdentyfikacyjne/NIP"/></div>
                        </div>
                      </div>
                      <table>
                        <thead>
                          <tr><th>Nazwa towaru / usługi</th><th>Ilość</th><th>Cena netto</th><th>Wartość netto</th></tr>
                        </thead>
                        <tbody>
                          <xsl:for-each select="//FaWiersz">
                            <tr>
                              <td><xsl:value-of select="P_7"/></td>
                              <td><xsl:value-of select="P_8B"/></td>
                              <td><xsl:value-of select="P_9A"/> PLN</td>
                              <td><xsl:value-of select="P_11"/> PLN</td>
                            </tr>
                          </xsl:for-each>
                        </tbody>
                      </table>
                      <div class="total">RAZEM DO ZAPŁATY: <xsl:value-of select="//P_15"/> PLN</div>
                      <div class="gov-stamp">
                        Dokument ustrukturyzowany KSeF FA(2). Wygenerowano bezpośrednio z właściwości obiektu bazy danych przez silnik XslCompiledTransform.
                      </div>
                    </div>
                  </body>
                </html>
              </xsl:template>
            </xsl:stylesheet>
            """;

            using var xmlDaneReader = XmlReader.Create(new StringReader(surowyXmlZKsef));
            using var styleXmlReader = XmlReader.Create(new StringReader(arkuszXslt));

            var xslt = new XslCompiledTransform();
            xslt.Load(styleXmlReader);

            using var stringWriter = new StringWriter();
            xslt.Transform(xmlDaneReader, null, stringWriter);

            return Content(stringWriter.ToString(), "text/html");
        }
    }
}