using System.Collections.Generic;
using System.Web.Mvc;

namespace Coaching.Models
{
    public class ApiEnvelope<T>
    {
        public int Code { get; set; }
        public string Message { get; set; }
        public T Value { get; set; }
    }

    public class PagedResult<T>
    {
        public PagedResult() { Items = new List<T>(); }
        public List<T> Items { get; set; }
        public int PageIndex { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
    }

    public class CoachingContentItem
    {
        public int Id { get; set; }
        public string PictureUrl { get; set; }
        public byte CategoryId { get; set; }
        public string CategoryTitle { get; set; }
        public string Title { get; set; }
        public string ShortDescription { get; set; }
        public string LongDescription { get; set; }
        public string CreateDateTime { get; set; }
    }

    public class CertificateItem
    {
        public string EnglishFirstName { get; set; }
        public string EnglishLastName { get; set; }
        public int Id { get; set; }
        public int? ProductId { get; set; }
        public string ProductName { get; set; }
        public string EnglishFullName { get; set; }
        public string PersonalPictureUrl { get; set; }
        public string CertificateTitle { get; set; }
        public string CertificateCode { get; set; }
        public string CertificateDate { get; set; }
    }

    public class CoachingContentIndexViewModel
    {
        public CoachingContentIndexViewModel()
        {
            Result = new PagedResult<CoachingContentItem>();
            Categories = new List<SelectListItem>
            {
                new SelectListItem { Value = "", Text = "همه دسته‌بندی‌ها" },
                new SelectListItem { Value = "1", Text = "دوره‌های برگزارشده" },
                new SelectListItem { Value = "2", Text = "دوره‌های آینده" },
                new SelectListItem { Value = "3", Text = "مجموعه‌های همکار" },
                new SelectListItem { Value = "4", Text = "اسلایدر" },
                new SelectListItem { Value = "5", Text = "انواع گواهینامه‌ها" },
                new SelectListItem { Value = "6", Text = "درباره ما" },
                new SelectListItem { Value = "7", Text = "فرصت‌های شغلی" },
                new SelectListItem { Value = "8", Text = "چرا Coaches Malaysia؟" },
                new SelectListItem { Value = "9", Text = "اسلایدر موبایل" }
            };
        }
        public PagedResult<CoachingContentItem> Result { get; set; }
        public IEnumerable<SelectListItem> Categories { get; set; }
        public byte? CategoryId { get; set; }
        public string Search { get; set; }
        public string Error { get; set; }
    }

    public class CoachingHomeViewModel
    {
        public CoachingHomeViewModel()
        {
            Sliders = new List<CoachingContentItem>();
            MobileSliders = new List<CoachingContentItem>();
            HeldCourses = new List<CoachingContentItem>();
            FutureCourses = new List<CoachingContentItem>();
            Partners = new List<CoachingContentItem>();
            CertificateTypes = new List<CoachingContentItem>();
        }

        public List<CoachingContentItem> Sliders { get; set; }
        public List<CoachingContentItem> MobileSliders { get; set; }
        public List<CoachingContentItem> HeldCourses { get; set; }
        public List<CoachingContentItem> FutureCourses { get; set; }
        public List<CoachingContentItem> Partners { get; set; }
        public List<CoachingContentItem> CertificateTypes { get; set; }
        public string Error { get; set; }
    }

    public class CoachingCoursesViewModel
    {
        public CoachingCoursesViewModel()
        {
            HeldCourses = new List<CoachingContentItem>();
            FutureCourses = new List<CoachingContentItem>();
        }
        public List<CoachingContentItem> HeldCourses { get; set; }
        public List<CoachingContentItem> FutureCourses { get; set; }
        public string Error { get; set; }
    }

    public class CoachingAboutViewModel
    {
        public CoachingContentItem Content { get; set; }
        public string Error { get; set; }
    }

    public class CertificateIndexViewModel
    {
        public CertificateIndexViewModel() { Result = new PagedResult<CertificateItem>(); }
        public PagedResult<CertificateItem> Result { get; set; }
        public string Search { get; set; }
        public int? ProductId { get; set; }
        public string Error { get; set; }
    }
}
