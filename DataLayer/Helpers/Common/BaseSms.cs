using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DataLayer.ViewModels;
using DataLayer.Entities;
using DataLayer.Enumarables;
using ExpressMapper.Extensions;

namespace DataLayer.Base
{
    public static class BaseSms
    {
        public static void SaveCourseEnrollmentSms(UnitOfWork context, Account account, Product product, string trackingCode, DateTime? sendAt = null)
        {
            if (context == null || account == null || product == null || string.IsNullOrWhiteSpace(account.Mobile)) return;
            var name = FirstName(account.FullName);
            var tracking = SafeTracking(trackingCode);
            var title = string.IsNullOrWhiteSpace(product.Name) ? "دوره آموزشی" : product.Name.Trim();
            var telegram = !string.IsNullOrWhiteSpace(product.LinkTelegram)
                ? product.LinkTelegram.Trim()
                : (BaseContent.WebsiteDetail == null ? "" : BaseContent.WebsiteDetail.Telegram ?? "");
            var body = name + " عزیز\r\nمربی ایران\r\nثبت نام شما در دوره " + title +
                       " با موفقیت انجام شد\r\nکد پیگیری شما: " + tracking;
            if (!string.IsNullOrWhiteSpace(telegram)) body += "\r\nکانال تلگرام: " + telegram;
            SaveNewSms(context, account.Mobile, Enum_SmsType.COURSE_ENROLL_SUCCESS, body, name, title, tracking, sendAt);
        }

        public static void SaveMediaCourseEnrollmentSms(UnitOfWork context, Account account, Product product, string trackingCode, int firstSessionId, DateTime? sendAt = null)
        {
            if (context == null || account == null || product == null || firstSessionId <= 0 || string.IsNullOrWhiteSpace(account.Mobile)) return;
            var name = FirstName(account.FullName);
            var tracking = SafeTracking(trackingCode);
            var title = string.IsNullOrWhiteSpace(product.Name) ? "دوره آموزشی" : product.Name.Trim();
            var body = name + " عزیز\r\nمربی ایران\r\nثبت نام شما در دوره " + title +
                       " بخش ویدئوهای آموزشی با موفقیت انجام شد\r\nکد پیگیری شما: " + tracking +
                       "\r\nلینک دسترسی به ویدیو کلاس:\r\nhttps://morabiiran.com/media/w/" + firstSessionId;
            SaveNewSms(context, account.Mobile, Enum_SmsType.MEDIA_COURSE_ENROLL_SUCCESS, body, name, title, tracking, sendAt);
        }

        public static void SavePrivateVideoEnrollmentSms(UnitOfWork context, Account account, string title, string trackingCode, DateTime? sendAt = null)
        {
            if (context == null || account == null || string.IsNullOrWhiteSpace(account.Mobile)) return;
            var name = FirstName(account.FullName);
            var safeTitle = string.IsNullOrWhiteSpace(title) ? "ویدئوی آموزشی" : title.Trim();
            var tracking = SafeTracking(trackingCode);
            var body = name + " عزیز\r\nمربی ایران\r\nثبت نام شما در دوره " + safeTitle +
                       " بخش ویدئوهای آموزشی با موفقیت انجام شد\r\nکد پیگیری شما: " + tracking +
                       "\r\nلینک دسترسی به ویدیو کلاس:\r\nhttps://morabiiran.com/media/my-videos";
            SaveNewSms(context, account.Mobile, Enum_SmsType.MEDIA_COURSE_ENROLL_SUCCESS, body, name, safeTitle, tracking, sendAt);
        }

        private static string FirstName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "کاربر";
            return fullName.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "کاربر";
        }

        private static string SafeTracking(string trackingCode)
        {
            return string.IsNullOrWhiteSpace(trackingCode) ? "ثبت-دستی" : trackingCode.Trim();
        }

        public static void SaveNewSms(UnitOfWork _context, string receiver, Enum_SmsType type, string body, string token1 = "", string token2 = "", string token3 = "", DateTime? sendAt = null)
        {
            try
            {
                string typeString = type.ToString().ToUpper();
                SmsType smsType = _context.SmsType.FirstOrDefault(p => p.Label == typeString);
                SmsNumber number = _context.SmsNumber.FirstOrDefault();
                int? smsTypeId = smsType == null ? default(int?) : smsType.ID;
                Sms message = new Sms()
                {
                    Body = body,
                    TypeId = smsTypeId,
                    CreateDatetime = DateTime.Now,
                    LastSendDatetime = sendAt ?? DateTime.Now,
                    Receive = receiver,
                    Sender = number?.Number,
                    Token1 = token1.Replace(" ", "_"),
                    Token2 = token2.Replace(" ", "_"),
                    Token3 = token3.Replace(" ", "_"),
                    IsSend = false,
                };
               _context.Sms. Insert(message);
                _context.Save();
            }
            catch (Exception) { }
        }

    }
}
