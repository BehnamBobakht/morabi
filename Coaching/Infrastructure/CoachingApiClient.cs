using Coaching.Models;
using System;
using System.Configuration;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;

namespace Coaching.Infrastructure
{
    public class CoachingApiClient
    {
        private static readonly HttpClient Client = CreateClient();
        private readonly JavaScriptSerializer _serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        public Task<PagedResult<CoachingContentItem>> GetContentsAsync(byte? categoryId, string search, int pageIndex, int pageSize)
        {
            var path = "cpr/coaching-content?pageIndex=" + pageIndex + "&pageSize=" + pageSize;
            if (categoryId.HasValue) path += "&categoryId=" + categoryId.Value;
            if (!string.IsNullOrWhiteSpace(search)) path += "&search=" + HttpUtility.UrlEncode(search.Trim());
            return GetAsync<PagedResult<CoachingContentItem>>(path);
        }

        public Task<CoachingContentItem> GetContentAsync(int id)
        {
            return GetAsync<CoachingContentItem>("cpr/coaching-content/" + id);
        }

        public Task<PagedResult<CertificateItem>> GetCertificatesAsync(string search, int? productId, int pageIndex, int pageSize)
        {
            var path = "cpr/certificates?pageIndex=" + pageIndex + "&pageSize=" + pageSize;
            if (productId.HasValue) path += "&productId=" + productId.Value;
            if (!string.IsNullOrWhiteSpace(search)) path += "&search=" + HttpUtility.UrlEncode(search.Trim());
            return GetAsync<PagedResult<CertificateItem>>(path);
        }

        private async Task<T> GetAsync<T>(string path)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, path))
            {
                request.Headers.Add("X-Coaching-Token", ConfigurationManager.AppSettings["CoachingApiToken"]);
                using (var response = await Client.SendAsync(request))
                {
                    response.EnsureSuccessStatusCode();
                    var json = await response.Content.ReadAsStringAsync();
                    var envelope = _serializer.Deserialize<ApiEnvelope<T>>(json);
                    if (envelope == null || envelope.Code != 1)
                        throw new InvalidOperationException(envelope == null ? "پاسخ API معتبر نیست." : envelope.Message);
                    return envelope.Value;
                }
            }
        }

        private static HttpClient CreateClient()
        {
            var request = HttpContext.Current == null ? null : HttpContext.Current.Request;
            var baseUrl = request != null && request.IsLocal
                ? ConfigurationManager.AppSettings["CoachingApiLocalBaseUrl"]
                : ConfigurationManager.AppSettings["CoachingApiBaseUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl)) throw new ConfigurationErrorsException("CoachingApiBaseUrl تنظیم نشده است.");
            return new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"), Timeout = TimeSpan.FromSeconds(20) };
        }
    }
}
