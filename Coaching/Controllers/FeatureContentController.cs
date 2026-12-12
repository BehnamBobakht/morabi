using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.Script.Serialization;

namespace Coaching.Models
{
    public class FeatureContentPageViewModel
    {
        public string PageTitle { get; set; }
        public string Eyebrow { get; set; }
        public string Title { get; set; }
        public string ShortDescription { get; set; }
        public string LongDescription { get; set; }
        public string PictureUrl { get; set; }
    }
}

namespace Coaching.Controllers
{
    internal static class FeatureContentLoader
    {
        public static async Task<Models.FeatureContentPageViewModel> LoadAsync(int categoryId, string pageTitle, string eyebrow)
        {
            var model = new Models.FeatureContentPageViewModel { PageTitle = pageTitle, Eyebrow = eyebrow, Title = pageTitle };
            var baseUrl = ConfigurationManager.AppSettings["CoachingApiBaseUrl"] ?? "https://morabiiran.com/";
            var token = ConfigurationManager.AppSettings["CoachingApiToken"];
            using (var client = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(15) })
            {
                if (!string.IsNullOrWhiteSpace(token)) client.DefaultRequestHeaders.Add("X-Coaching-Token", token);
                var serializer = new JavaScriptSerializer();
                Dictionary<string, object> item = null;
                var urls = new[]
                {
                    "cpr/coaching-content?categoryId=" + categoryId + "&pageIndex=1&pageSize=50",
                    "cpr/coaching-content?pageIndex=1&pageSize=50"
                };
                for (var requestIndex = 0; requestIndex < urls.Length && item == null; requestIndex++)
                {
                    var response = await client.GetAsync(urls[requestIndex]);
                    if (!response.IsSuccessStatusCode) continue;
                    var root = serializer.DeserializeObject(await response.Content.ReadAsStringAsync());
                    item = FindContent(root, categoryId, requestIndex == 0);
                }
                if (item == null) return model;
                model.Title = Text(item, "Title") ?? pageTitle;
                model.ShortDescription = Text(item, "ShortDescription");
                model.LongDescription = Text(item, "LongDescription");
                model.PictureUrl = Text(item, "PictureUrl") ?? Text(item, "ImageUrl");
                return model;
            }
        }

        private static object Get(Dictionary<string, object> source, string name)
        {
            if (source == null) return null;
            foreach (var pair in source)
                if (string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase)) return pair.Value;
            return null;
        }
        private static string Text(Dictionary<string, object> source, string name) { var value = Get(source, name); return value == null ? null : Convert.ToString(value); }
        private static int ToInt(object value) { int result; return value != null && int.TryParse(Convert.ToString(value), out result) ? result : 0; }
        private static Dictionary<string, object> FindContent(object node, int categoryId, bool allowFilteredItem)
        {
            var dictionary = node as Dictionary<string, object>;
            if (dictionary != null)
            {
                var categoryValue = Get(dictionary, "CategoryId") ?? Get(dictionary, "Category");
                var hasContent = Get(dictionary, "Title") != null && (Get(dictionary, "LongDescription") != null || Get(dictionary, "ShortDescription") != null);
                if ((categoryValue != null && ToInt(categoryValue) == categoryId) || (allowFilteredItem && categoryValue == null && hasContent)) return dictionary;
                foreach (var pair in dictionary)
                {
                    var found = FindContent(pair.Value, categoryId, allowFilteredItem);
                    if (found != null) return found;
                }
            }
            else
            {
                var values = node as IEnumerable;
                if (values != null && !(node is string))
                    foreach (var value in values)
                    {
                        var found = FindContent(value, categoryId, allowFilteredItem);
                        if (found != null) return found;
                    }
            }
            return null;
        }
    }

    public class CareerOpportunitiesController : Controller
    {
        [HttpGet]
        public async Task<ActionResult> Index() { return View("~/Views/Shared/FeatureContent.cshtml", await FeatureContentLoader.LoadAsync(7, "Career Opportunities", "Build Your Future With Us")); }
    }

    public class WhyChooseUsController : Controller
    {
        [HttpGet]
        public async Task<ActionResult> Index() { return View("~/Views/Shared/FeatureContent.cshtml", await FeatureContentLoader.LoadAsync(8, "Why Choose Coaches Malaysia?", "Professional Education Across Asia")); }
    }
}
