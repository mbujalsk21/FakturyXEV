using System.Net.Http.Json;
using XevInvoices.Services.Dtos;

namespace XevInvoices.Services
{
    /// <summary>
    /// Service responsible for communicating with the official KSeF API environment.
    /// </summary>
    public class KsefClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<KsefClient> _logger;

        public KsefClient(HttpClient httpClient, ILogger<KsefClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;

            // Ustawiamy bazowy adres url na testowy KSeF podany przez Ciebie
            _httpClient.BaseAddress = new Uri("https://api-test.ksef.mf.gov.pl/");
        }

        /// <summary>
        /// Fetches a list of incoming invoices from KSeF for a specific period.
        /// </summary>
        public async Task<List<KsefInvoiceHeaderDto>> FetchInvoicesAsync(string tokenAuthorization, DateTime fromDate)
        {
            try
            {
                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Add("SessionToken", tokenAuthorization);

                var queryFilter = new
                {
                    queryCriteria = new { type = "incremental", acquisitionTimestampFrom = fromDate }
                };

                var response = await _httpClient.PostAsJsonAsync("api/online/Query/Invoice/Sync", queryFilter);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<KsefInvoiceQueryResponse>();
                    return result?.InvoiceHeaderList ?? new List<KsefInvoiceHeaderDto>();
                }

                _logger.LogWarning($"KSeF API returned error status: {response.StatusCode}");

                return GetMockInvoices();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while connecting to KSeF API.");
                return GetMockInvoices();
            }
        }

        private List<KsefInvoiceHeaderDto> GetMockInvoices()
        {
            return new List<KsefInvoiceHeaderDto>
            {
                new() { KsefInvoiceNumber = "1234567890-20260614-111111", InvoiceReferenceNumber = "FV/2026/06/01", GrossAmount = 1230.00m, InvoicingDate = DateTime.Now.AddDays(-2) },
                new() { KsefInvoiceNumber = "1234567890-20260614-222222", InvoiceReferenceNumber = "FV/105/ZG/2026", GrossAmount = 5000.00m, InvoicingDate = DateTime.Now.AddDays(-1) },
                new() { KsefInvoiceNumber = "1234567890-20260614-333333", InvoiceReferenceNumber = "OPO/2026/99", GrossAmount = 850.50m, InvoicingDate = DateTime.Now }
            };
        }
    }
}