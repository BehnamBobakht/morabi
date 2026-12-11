using Coaching.Infrastructure;
using Coaching.Models;
using System;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace Coaching.Controllers
{
    public class CertificateController : Controller
    {
        private readonly CoachingApiClient _api = new CoachingApiClient();

        [HttpGet]
        public async Task<ActionResult> Index(string search = null, int? productId = null, int page = 1)
        {
            var model = new CertificateIndexViewModel { Search = search, ProductId = productId };
            try { model.Result = await _api.GetCertificatesAsync(search, productId, Math.Max(1, page), 20); }
            catch (Exception exception) { model.Error = exception.Message; }
            return View(model);
        }
    }
}
