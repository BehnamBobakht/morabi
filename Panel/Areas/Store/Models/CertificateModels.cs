using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace Panel.Areas.Store.Models
{
    public class CertificateListItemModel
    {
        public int ID { get; set; }
        public int? AccountId { get; set; }
        public int? ProductId { get; set; }
        public string EnglishFirstName { get; set; }
        public string EnglishLastName { get; set; }
        public string PersonalPictureUrl { get; set; }
        public string CertificateTitle { get; set; }
        public string CertificateCode { get; set; }
        public DateTime CertificateDate { get; set; }
        public byte CreationMode { get; set; }
        public DateTime CreatedDateTime { get; set; }
        public string Mobile { get; set; }
        public string ProductName { get; set; }
    }

    public class CertificateIndexModel
    {
        public CertificateIndexModel()
        {
            Certificates = new List<CertificateListItemModel>();
            Products = new List<SelectListItem>();
        }

        public IList<CertificateListItemModel> Certificates { get; set; }
        public IEnumerable<SelectListItem> Products { get; set; }
        public string Search { get; set; }
        public int? ProductId { get; set; }
        public int PageIndex { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
    }

    public class CertificateManualCreateModel
    {
        [Required(ErrorMessage = "نام انگلیسی الزامی است.")]
        [StringLength(100)]
        public string EnglishFirstName { get; set; }

        [Required(ErrorMessage = "نام خانوادگی انگلیسی الزامی است.")]
        [StringLength(100)]
        public string EnglishLastName { get; set; }

        [Required(ErrorMessage = "عنوان گواهینامه الزامی است.")]
        [StringLength(300)]
        public string CertificateTitle { get; set; }

        [Required(ErrorMessage = "تاریخ گواهینامه الزامی است.")]
        public DateTime? CertificateDate { get; set; }

        public int? ProductId { get; set; }
        public bool AutoGenerateCode { get; set; }

        [StringLength(10)]
        public string CertificateCode { get; set; }
    }

    public class CertificateSelectedCreateModel
    {
        public int[] AccountIds { get; set; }

        [Required(ErrorMessage = "عنوان گواهینامه الزامی است.")]
        [StringLength(300)]
        public string CertificateTitle { get; set; }

        [Required(ErrorMessage = "تاریخ گواهینامه الزامی است.")]
        public DateTime? CertificateDate { get; set; }
    }

    public class CertificateCourseCreateModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "دوره را انتخاب کنید.")]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "عنوان گواهینامه الزامی است.")]
        [StringLength(300)]
        public string CertificateTitle { get; set; }

        [Required(ErrorMessage = "تاریخ گواهینامه الزامی است.")]
        public DateTime? CertificateDate { get; set; }
    }

    public class CertificateAccountSnapshot
    {
        public int ID { get; set; }
        public string FullName { get; set; }
        public string Mobile { get; set; }
        public string EnglishFirstName { get; set; }
        public string EnglishLastName { get; set; }
        public int? PictureId { get; set; }
        public string PictureUrl { get; set; }
    }
}
