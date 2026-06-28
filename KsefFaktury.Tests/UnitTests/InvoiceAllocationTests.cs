using KsefFaktury.Controllers;
using KsefFaktury.Data;
using KsefFaktury.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace KsefFaktury.Tests
{
    public class InvoiceAllocationTests
    {
        private AppDbContext GetInMemoryDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        [Fact]
        public async Task AddAllocation_ShouldBlock_WhenTotalExceeds100Percent()
        {
            // ARRANGE
            var db = GetInMemoryDb();

            var invoice = new Invoice
            {
                Id = 1,
                InvoiceNumber = "FV/TEST/BLOKADA",
                TotalAmount = 1000m,
                Allocations = new List<InvoiceAllocation>
                {
                    new InvoiceAllocation { ProjectId = 1, Percentage = 0.80m, AllocatedAmount = 800m }
                }
            };

            db.Invoices.Add(invoice);
            await db.SaveChangesAsync();

            var controller = new InvoicesController(db, null!);

            controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());

            // ACT
            await controller.AddAllocation(invoiceId: 1, projectId: 2, percentage: 30m);

            // ASSERT
            var invoiceInDb = await db.Invoices.Include(i => i.Allocations).FirstAsync(i => i.Id == 1);

            Assert.Single(invoiceInDb.Allocations);
            Assert.Equal("Błąd: Suma udziałów przekroczyłaby 100%!", controller.TempData["ErrorMessage"]);
        }

        [Fact]
        public async Task AddAllocation_ShouldCalculateCorrectAmount_WhenMathIsValid()
        {
            // ARRANGE
            var db = GetInMemoryDb();
            var invoice = new Invoice { Id = 2, InvoiceNumber = "FV/TEST/SUKCES", TotalAmount = 500m };

            db.Invoices.Add(invoice);
            await db.SaveChangesAsync();

            var controller = new InvoicesController(db, null!);
            controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());

            // ACT (Przypisujemy bezpieczne 40%)
            await controller.AddAllocation(invoiceId: 2, projectId: 1, percentage: 40m);

            // ASSERT
            var invoiceInDb = await db.Invoices.Include(i => i.Allocations).FirstAsync(i => i.Id == 2);

            Assert.Single(invoiceInDb.Allocations);
            Assert.Equal(0.40m, invoiceInDb.Allocations.First().Percentage);
            Assert.Equal(200m, invoiceInDb.Allocations.First().AllocatedAmount);
            Assert.Equal("Pomyślnie przypisano część kosztów do projektu.", controller.TempData["SuccessMessage"]);
        }
    }
}