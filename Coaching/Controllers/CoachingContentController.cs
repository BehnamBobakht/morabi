using Coaching.Infrastructure;
using Coaching.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace Coaching.Controllers
{
    public class CoachingContentController : Controller
    {
        private readonly CoachingApiClient _api = new CoachingApiClient();

        [HttpGet]
        public async Task<ActionResult> Index()
        {
            var model = new CoachingHomeViewModel();
            try
            {
                var heldTask = _api.GetContentsAsync(1, null, 1, 100);
                var futureTask = _api.GetContentsAsync(2, null, 1, 100);
                var partnersTask = _api.GetContentsAsync(3, null, 1, 100);
                var slidersTask = _api.GetContentsAsync(4, null, 1, 100);
                var mobileSlidersTask = _api.GetContentsAsync(9, null, 1, 100);
                var certificatesTask = _api.GetContentsAsync(5, null, 1, 100);
                await Task.WhenAll(heldTask, futureTask, partnersTask, slidersTask, mobileSlidersTask, certificatesTask);

                model.HeldCourses = heldTask.Result.Items.ToList();
                model.FutureCourses = futureTask.Result.Items.ToList();
                model.Partners = partnersTask.Result.Items.ToList();
                model.Sliders = slidersTask.Result.Items.ToList();
                model.MobileSliders = mobileSlidersTask.Result.Items.ToList();
                model.CertificateTypes = certificatesTask.Result.Items.ToList();
            }
            catch (Exception exception) { model.Error = exception.Message; }
            return View(model);
        }

        [HttpGet]
        public async Task<ActionResult> Details(int id)
        {
            if (id <= 0) return HttpNotFound();
            try
            {
                var model = await _api.GetContentAsync(id);
                if (model == null || (model.CategoryId != 1 && model.CategoryId != 2 && model.CategoryId != 5)) return HttpNotFound();
                return View(model);
            }
            catch { return HttpNotFound(); }
        }

        [HttpGet]
        public async Task<ActionResult> Courses()
        {
            var model = new CoachingCoursesViewModel();
            try
            {
                var heldTask = _api.GetContentsAsync(1, null, 1, 100);
                var futureTask = _api.GetContentsAsync(2, null, 1, 100);
                await Task.WhenAll(heldTask, futureTask);
                model.HeldCourses = heldTask.Result.Items.ToList();
                model.FutureCourses = futureTask.Result.Items.ToList();
            }
            catch (Exception exception) { model.Error = exception.Message; }
            return View(model);
        }

        [HttpGet]
        public async Task<ActionResult> About()
        {
            var model = new CoachingAboutViewModel();
            try
            {
                var result = await _api.GetContentsAsync(6, null, 1, 1);
                var summary = result.Items.FirstOrDefault();
                if (summary != null)
                    model.Content = await _api.GetContentAsync(summary.Id);
            }
            catch (Exception exception) { model.Error = exception.Message; }
            return View(model);
        }
    }
}
