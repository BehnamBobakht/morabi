using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace Panel.Areas.Content.Models
{
    public enum CoachingContentCategory : byte
    {
        HeldCourses = 1,
        FutureCourses = 2,
        Collaborations = 3,
        Slider = 4,
        CertificateTypes = 5,
        AboutUs = 6,
        [Display(Name = "فرصت‌های شغلی")]
        CareerOpportunities = 7,
        [Display(Name = "چرا Coaches Malaysia؟")]
        WhyChooseCoachesMalaysia = 8,
        [Display(Name = "اسلایدر موبایل")]
        MobileSlider = 9
    }

    public static class CoachingContentCategories
    {
        public static string GetTitle(byte categoryId)
        {
            switch ((CoachingContentCategory)categoryId)
            {
                case CoachingContentCategory.HeldCourses:
                    return "دوره‌های برگزارشده";
                case CoachingContentCategory.FutureCourses:
                    return "دوره‌هایی که در آینده برگزار می‌شود";
                case CoachingContentCategory.Collaborations:
                    return "مجموعه‌هایی که با آن‌ها همکاری داشتیم";
                case CoachingContentCategory.Slider:
                    return "اسلایدر";
                case CoachingContentCategory.CertificateTypes:
                    return "انواع گواهینامه‌ها";
                case CoachingContentCategory.AboutUs:
                    return "درباره ما";
            case CoachingContentCategory.CareerOpportunities:
                return "فرصت‌های شغلی";
            case CoachingContentCategory.WhyChooseCoachesMalaysia:
                return "چرا Coaches Malaysia؟";
            case CoachingContentCategory.MobileSlider:
                return "اسلایدر موبایل";
            default:
                    return "نامشخص";
            }
        }

        public static IEnumerable<SelectListItem> GetSelectList(byte? selected = null, bool includeAll = false)
        {
            var items = new List<SelectListItem>();
            if (includeAll)
                items.Add(new SelectListItem { Value = string.Empty, Text = "همه دسته‌بندی‌ها", Selected = !selected.HasValue });

            for (byte id = 1; id <= 9; id++)
            {
                items.Add(new SelectListItem
                {
                    Value = id.ToString(),
                    Text = GetTitle(id),
                    Selected = selected.HasValue && selected.Value == id
                });
            }
            return items;
        }
    }

    public class CoachingContentFormModel
    {
        public int ID { get; set; }
        public int? PictureId { get; set; }
        public string PictureUrl { get; set; }

        [Range(1, 9, ErrorMessage = "دسته‌بندی را انتخاب کنید.")]
        public byte CategoryId { get; set; }

        [Required(ErrorMessage = "عنوان الزامی است.")]
        [StringLength(300, ErrorMessage = "عنوان حداکثر ۳۰۰ کاراکتر است.")]
        public string Title { get; set; }

        [StringLength(1000, ErrorMessage = "توضیحات کوتاه حداکثر ۱۰۰۰ کاراکتر است.")]
        public string ShortDescription { get; set; }

        [AllowHtml]
        public string LongDescription { get; set; }
    }

    public class CoachingContentListItemModel
    {
        public int ID { get; set; }
        public int? PictureId { get; set; }
        public string PictureUrl { get; set; }
        public byte CategoryId { get; set; }
        public string Title { get; set; }
        public string ShortDescription { get; set; }
        public DateTime CreateDateTime { get; set; }
        public DateTime? UpdateDateTime { get; set; }

        public string CategoryTitle
        {
            get { return CoachingContentCategories.GetTitle(CategoryId); }
        }
    }

    public class CoachingContentIndexModel
    {
        public CoachingContentIndexModel()
        {
            Items = new List<CoachingContentListItemModel>();
        }

        public IList<CoachingContentListItemModel> Items { get; set; }
        public string Search { get; set; }
        public byte? CategoryId { get; set; }
        public int PageIndex { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
    }
}

