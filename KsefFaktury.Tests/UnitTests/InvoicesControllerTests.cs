using KsefFaktury.Controllers;
using KsefFaktury.Data;
using KsefFaktury.Models;
using KsefFaktury.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace KsefFaktury.Tests
{
    public class InvoicesControllerTests
    {
        private AppDbContext GetInMemoryDb()
        {
            return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options);
        }

        [Fact]
        public async Task BulkDeactivate_ShouldDeactivateAllSelectedInvoices()
        {
            // Arrange
            var db = GetInMemoryDb();
            db.Invoices.AddRange(new List<Invoice>
            {
                new Invoice { Id = 10, InvoiceNumber = "F1", ExternalId = "K1", IsActive = true, IssueDate = DateTime.Now },
                new Invoice { Id = 11, InvoiceNumber = "F2", ExternalId = "K2", IsActive = true, IssueDate = DateTime.Now },
                new Invoice { Id = 12, InvoiceNumber = "F3", ExternalId = "K3", IsActive = true, IssueDate = DateTime.Now }
            });
            await db.SaveChangesAsync();

            var controller = new InvoicesController(db, null!); // KsefClient niepotrzebny do tej akcji
            controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());

            // Zaznaczamy do usunięcia faktury o ID 10 i 11
            var idsToDeactivate = new List<int> { 10, 11 };

            // Act
            await controller.BulkDeactivate(idsToDeactivate, returnToActive: true);

            // Assert
            Assert.False(db.Invoices.Find(10)?.IsActive);
            Assert.False(db.Invoices.Find(11)?.IsActive);
            Assert.True(db.Invoices.Find(12)?.IsActive); // Ta miała zostać aktywna
            Assert.Equal("Zdezaktywowano pomyślnie 2 faktur(y).", controller.TempData["SuccessMessage"]);
        }

        [Fact]
        public async Task DeleteAllocation_ShouldRemoveAllocation_AndFreeInvoiceFunds()
        {
            // Arrange
            var db = GetInMemoryDb();
            var invoice = new Invoice
            {
                Id = 1,
                InvoiceNumber = "FV/1",
                ExternalId = "K1",
                TotalAmount = 1000m,
                IssueDate = DateTime.Now,
                Allocations = new List<InvoiceAllocation>
                {
                    new InvoiceAllocation { Id = 100, ProjectId = 1, Percentage = 0.5m, AllocatedAmount = 500m }
                }
            };
            db.Invoices.Add(invoice);
            await db.SaveChangesAsync();

            var controller = new InvoicesController(db, null!);
            controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());

            // Act
            await controller.DeleteAllocation(allocationId: 100);

            // Assert
            var updatedInvoice = await db.Invoices.Include(i => i.Allocations).FirstAsync(i => i.Id == 1);

            Assert.Empty(updatedInvoice.Allocations); // Brak przypisań
            Assert.Equal(0m, updatedInvoice.Allocations.Sum(a => a.AllocatedAmount)); // Środki wróciły do puli (0 zł zajęte)
            Assert.Equal("Usunięto przypisanie. Środki wróciły do puli faktury.", controller.TempData["SuccessMessage"]);
        }
        [Fact]
        public async Task Sync_ShouldRedirectToIndex_AndSetTempDataMessage()
        {
            // Arrange
            var db = GetInMemoryDb();
            var fakeHttpClient = new HttpClient();
            var fakeLogger = NullLogger<KsefClient>.Instance;

            var ksefClient = new KsefClient(fakeHttpClient, fakeLogger);
            var controller = new InvoicesController(db, ksefClient);
            controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());

            // Act
            var result = await controller.Sync();

            // Assert
            var redirectToActionResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirectToActionResult.ActionName);

            var aktualnyKomunikat = controller.TempData["InfoMessage"]
                                 ?? controller.TempData["SuccessMessage"]
                                 ?? controller.TempData["ErrorMessage"];

            Assert.NotNull(aktualnyKomunikat);
        }
    }
}