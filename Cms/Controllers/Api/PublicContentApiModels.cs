using System;
using System.Collections.Generic;

namespace Cms.Controllers.Api
{
    public class ApiPagedList<T>
    {
        public ApiPagedList()
        {
            Items = new List<T>();
        }

        public IList<T> Items { get; set; }
        public int PageIndex { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages
        {
            get { return PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize); }
        }
    }

    public class CertificateApiItem
    {
        public int Id { get; set; }
        public int? ProductId { get; set; }
        public string ProductName { get; set; }
        public string EnglishFirstName { get; set; }
        public string EnglishLastName { get; set; }
        public string EnglishFullName
        {
            get { return ((EnglishFirstName ?? string.Empty) + " " + (EnglishLastName ?? string.Empty)).Trim(); }
        }
        public string PersonalPictureUrl { get; set; }
        public string CertificateTitle { get; set; }
        public string CertificateCode { get; set; }
        public string CertificateDate { get; set; }
        public byte CreationMode { get; set; }
        public string CreatedDateTime { get; set; }
    }

    public class CoachingContentApiItem
    {
        public int Id { get; set; }
        public int? PictureId { get; set; }
        public string PictureUrl { get; set; }
        public byte CategoryId { get; set; }
        public string CategoryTitle
        {
            get { return CoachingContentCategoryTitle.Get(CategoryId); }
        }
        public string Title { get; set; }
        public string ShortDescription { get; set; }
        public string LongDescription { get; set; }
        public DateTime CreateDateTime { get; set; }
        public DateTime? UpdateDateTime { get; set; }
    }

    internal static class CoachingContentCategoryTitle
    {
        public static string Get(byte categoryId)
        {
            switch (categoryId)
            {
                case 1: return "دوره‌های برگزارشده";
                case 2: return "دوره‌هایی که در آینده برگزار می‌شود";
                case 3: return "مجموعه‌هایی که با آن‌ها همکاری داشتیم";
                case 4: return "اسلایدر";
                case 5: return "انواع گواهینامه‌ها";
                case 6: return "درباره ما";
                case 7: return "فرصت‌های شغلی";
                case 8: return "چرا Coaches Malaysia؟";
                case 9: return "اسلایدر موبایل";
                default: return "نامشخص";
            }
        }
    }
}
