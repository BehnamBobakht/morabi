using DataLayer.Base;
using DataLayer.Entities;
using DataLayer.Enumarables;
using Panel.Areas.Store.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.EntityClient;
using System.Data.SqlClient;
using System.Linq;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;

namespace Panel.Areas.Store.Controllers
{
    public class CertificateController : Controller
    {
        private readonly UnitOfWork _context = new UnitOfWork();
        private const int PageSize = 30;
        private const string CodeLetters = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        private const string CodeDigits = "23456789";
        private const string CodeCharacters = CodeLetters + CodeDigits;

        [HttpGet]
        public ActionResult Index(string search = null, int? productId = null, int page = 1)
        {
            CheckPermission(Enum_Permission.Product);
            page = Math.Max(1, page);

            var model = new CertificateIndexModel
            {
                Search = search,
                ProductId = productId,
                PageIndex = page,
                PageSize = PageSize,
                Products = GetProducts(productId)
            };

            using (var connection = CreateSqlConnection())
            {
                connection.Open();
                model.TotalCount = CountCertificates(connection, search, productId);
                model.Certificates = GetCertificates(connection, search, productId, page, PageSize);
            }

            return View(model);
        }

        [HttpGet]
        public ActionResult UserSearch(string q = null)
        {
            CheckPermission(Enum_Permission.Product);
            var accounts = new List<CertificateAccountSnapshot>();
            using (var connection = CreateSqlConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
SELECT TOP (20)
    a.ID,
    LTRIM(RTRIM(ISNULL(a.FullName,N'') + N' ' + ISNULL(a.LatName,N''))) FullName,
    a.Mobile,
    a.FullNameEn EnglishFirstName,
    a.LatNameEn EnglishLastName,
    a.PictureId,
    REPLACE(pic.Url,'SYSTEM_TYPE_PANEL','/panel') PictureUrl
FROM dbo.Account a
LEFT JOIN dbo.Picture pic ON pic.ID=a.PictureId
WHERE ISNULL(a.Deleted,0)=0
  AND (@Q=N'' OR a.FullName LIKE N'%'+@Q+N'%' OR a.LatName LIKE N'%'+@Q+N'%'
       OR a.FullNameEn LIKE N'%'+@Q+N'%' OR a.LatNameEn LIKE N'%'+@Q+N'%'
       OR a.Mobile LIKE N'%'+@Q+N'%')
ORDER BY a.ID DESC;";
                command.Parameters.Add("@Q", SqlDbType.NVarChar, 150).Value = (q ?? string.Empty).Trim();
                connection.Open();
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) accounts.Add(ReadAccount(reader));
            }

            return Json(new { items = accounts }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateManual(CertificateManualCreateModel model, HttpPostedFileBase personalPictureFile)
        {
            CheckPermission(Enum_Permission.Product_Edit);
            var code = NormalizeCode(model.CertificateCode);
            if (!model.AutoGenerateCode && !IsValidCode(code))
                ModelState.AddModelError("CertificateCode", "کد گواهی باید دقیقاً ۱۰ کاراکتر و ترکیبی از حروف انگلیسی و اعداد باشد.");

            if (!ModelState.IsValid)
            {
                TempData["CertificateError"] = JoinModelErrors();
                return RedirectToAction("Index");
            }

            try
            {
                int? pictureId = personalPictureFile != null && personalPictureFile.ContentLength > 0
                    ? (int?)_context.Picture.CreateAndUpload(Enum_Code.SYSTEM_TYPE_PANEL, personalPictureFile).ID
                    : null;
                using (var connection = CreateSqlConnection())
                {
                    connection.Open();
                    if (model.AutoGenerateCode) code = GenerateUniqueCode(connection, null);
                    else if (CodeExists(connection, null, code))
                        throw new InvalidOperationException("این کد گواهی قبلاً استفاده شده است.");

                    InsertCertificate(connection, null, null, model.ProductId,
                        model.EnglishFirstName, model.EnglishLastName, pictureId,
                        model.CertificateTitle, code, model.CertificateDate.Value, 1, CurrentSiteUserId());
                }
                TempData["CertificateSuccess"] = "گواهینامه تکی با کد " + code + " ثبت شد.";
            }
            catch (Exception exception)
            {
                TempData["CertificateError"] = FriendlyError(exception);
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateForSelected(CertificateSelectedCreateModel model)
        {
            CheckPermission(Enum_Permission.Product_Edit);
            var accountIds = (model.AccountIds ?? new int[0]).Where(x => x > 0).Distinct().ToArray();
            if (accountIds.Length == 0)
                ModelState.AddModelError("AccountIds", "حداقل یک کاربر را انتخاب کنید.");
            if (!ModelState.IsValid)
            {
                TempData["CertificateError"] = JoinModelErrors();
                return RedirectToAction("Index");
            }

            try
            {
                CreateBatch(accountIds, null, model.CertificateTitle, model.CertificateDate.Value, 2);
            }
            catch (Exception exception)
            {
                TempData["CertificateError"] = FriendlyError(exception);
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateForCourse(CertificateCourseCreateModel model)
        {
            CheckPermission(Enum_Permission.Product_Edit);
            if (!ModelState.IsValid)
            {
                TempData["CertificateError"] = JoinModelErrors();
                return RedirectToAction("Index");
            }

            try
            {
                int[] accountIds;
                using (var connection = CreateSqlConnection())
                {
                    connection.Open();
                    accountIds = GetCourseBuyerIds(connection, model.ProductId).ToArray();
                }
                if (accountIds.Length == 0)
                {
                    TempData["CertificateError"] = "برای این دوره هیچ خریدار موفقی پیدا نشد.";
                    return RedirectToAction("Index");
                }
                CreateBatch(accountIds, model.ProductId, model.CertificateTitle, model.CertificateDate.Value, 3);
            }
            catch (Exception exception)
            {
                TempData["CertificateError"] = FriendlyError(exception);
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            CheckPermission(Enum_Permission.Product_Delete);
            try
            {
                using (var connection = CreateSqlConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "DELETE dbo.Certificate WHERE ID=@ID";
                    command.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                    connection.Open();
                    command.ExecuteNonQuery();
                }
                TempData["CertificateSuccess"] = "گواهینامه حذف شد.";
            }
            catch (Exception exception)
            {
                TempData["CertificateError"] = FriendlyError(exception);
            }
            return RedirectToAction("Index");
        }

        private void CreateBatch(IEnumerable<int> accountIds, int? productId, string title, DateTime date, byte mode)
        {
            var inserted = 0;
            var duplicate = 0;
            var incomplete = new List<string>();
            var siteUserId = CurrentSiteUserId();
            using (var connection = CreateSqlConnection())
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        foreach (var accountId in accountIds.Distinct())
                        {
                            var account = GetAccount(connection, transaction, accountId);
                            if (account == null) continue;
                            if (string.IsNullOrWhiteSpace(account.EnglishFirstName) ||
                                string.IsNullOrWhiteSpace(account.EnglishLastName))
                            {
                                incomplete.Add((string.IsNullOrWhiteSpace(account.FullName) ? "کاربر " + account.ID : account.FullName) + " (" + account.Mobile + ")");
                                continue;
                            }
                            if (CertificateIdentityExists(connection, transaction, account.ID, productId, title, date))
                            {
                                duplicate++;
                                continue;
                            }
                            var code = GenerateUniqueCode(connection, transaction);
                            InsertCertificate(connection, transaction, account.ID, productId,
                                account.EnglishFirstName, account.EnglishLastName, account.PictureId,
                                title, code, date, mode, siteUserId);
                            inserted++;
                        }
                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }

            TempData["CertificateSuccess"] = inserted + " گواهینامه ایجاد شد" +
                (duplicate > 0 ? " و " + duplicate + " مورد تکراری رد شد." : ".");
            if (incomplete.Any())
                TempData["CertificateError"] = incomplete.Count + " کاربر به دلیل نداشتن نام انگلیسی کامل ثبت نشدند: " +
                    string.Join("، ", incomplete.Take(8));
        }

        private static void InsertCertificate(SqlConnection connection, SqlTransaction transaction,
            int? accountId, int? productId, string firstName, string lastName, int? pictureId,
            string title, string code, DateTime date, byte mode, int? siteUserId)
        {
            date = NormalizeCertificateDate(date);
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = @"
INSERT dbo.Certificate
(AccountId,ProductId,EnglishFirstName,EnglishLastName,PersonalPictureId,
 CertificateTitle,CertificateCode,CertificateDate,CreationMode,CreatedBySiteUserId)
VALUES
(@AccountId,@ProductId,@FirstName,@LastName,@PictureId,
 @Title,@Code,@Date,@Mode,@SiteUserId);";
                command.Parameters.Add("@AccountId", SqlDbType.Int).Value = DbValue(accountId);
                command.Parameters.Add("@ProductId", SqlDbType.Int).Value = DbValue(productId);
                command.Parameters.Add("@FirstName", SqlDbType.NVarChar, 100).Value = firstName.Trim();
                command.Parameters.Add("@LastName", SqlDbType.NVarChar, 100).Value = lastName.Trim();
                command.Parameters.Add("@PictureId", SqlDbType.Int).Value = DbValue(pictureId);
                command.Parameters.Add("@Title", SqlDbType.NVarChar, 300).Value = title.Trim();
                command.Parameters.Add("@Code", SqlDbType.VarChar, 10).Value = code;
                command.Parameters.Add("@Date", SqlDbType.Date).Value = date.Date;
                command.Parameters.Add("@Mode", SqlDbType.TinyInt).Value = mode;
                command.Parameters.Add("@SiteUserId", SqlDbType.Int).Value = DbValue(siteUserId);
                command.ExecuteNonQuery();
            }
        }

        private static CertificateAccountSnapshot GetAccount(SqlConnection connection, SqlTransaction transaction, int accountId)
        {
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = @"
SELECT TOP (1) a.ID,
 LTRIM(RTRIM(ISNULL(a.FullName,N'')+N' '+ISNULL(a.LatName,N''))) FullName,
 a.Mobile,a.FullNameEn EnglishFirstName,a.LatNameEn EnglishLastName,a.PictureId,
 REPLACE(pic.Url,'SYSTEM_TYPE_PANEL','/panel') PictureUrl
FROM dbo.Account a LEFT JOIN dbo.Picture pic ON pic.ID=a.PictureId
WHERE a.ID=@ID AND ISNULL(a.Deleted,0)=0;";
                command.Parameters.Add("@ID", SqlDbType.Int).Value = accountId;
                using (var reader = command.ExecuteReader())
                    return reader.Read() ? ReadAccount(reader) : null;
            }
        }

        private static CertificateAccountSnapshot ReadAccount(SqlDataReader reader)
        {
            return new CertificateAccountSnapshot
            {
                ID = Convert.ToInt32(reader["ID"]),
                FullName = Convert.ToString(reader["FullName"]),
                Mobile = Convert.ToString(reader["Mobile"]),
                EnglishFirstName = Convert.ToString(reader["EnglishFirstName"]),
                EnglishLastName = Convert.ToString(reader["EnglishLastName"]),
                PictureId = reader["PictureId"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["PictureId"]),
                PictureUrl = Convert.ToString(reader["PictureUrl"])
            };
        }

        private static bool CertificateIdentityExists(SqlConnection connection, SqlTransaction transaction,
            int accountId, int? productId, string title, DateTime date)
        {
            date = NormalizeCertificateDate(date);
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = @"
SELECT CASE WHEN EXISTS(
 SELECT 1 FROM dbo.Certificate
 WHERE AccountId=@AccountId
   AND ((@ProductId IS NULL AND ProductId IS NULL) OR ProductId=@ProductId)
   AND CertificateTitle=@Title AND CertificateDate=@Date
) THEN 1 ELSE 0 END;";
                command.Parameters.Add("@AccountId", SqlDbType.Int).Value = accountId;
                command.Parameters.Add("@ProductId", SqlDbType.Int).Value = DbValue(productId);
                command.Parameters.Add("@Title", SqlDbType.NVarChar, 300).Value = title.Trim();
                command.Parameters.Add("@Date", SqlDbType.Date).Value = date.Date;
                return Convert.ToBoolean(command.ExecuteScalar());
            }
        }

        private static DateTime NormalizeCertificateDate(DateTime value)
        {
            if (value.Year <= 2100) return value.Date;
            var calendar = new PersianCalendar();
            return new DateTime(calendar.GetYear(value), calendar.GetMonth(value), calendar.GetDayOfMonth(value));
        }

        private static IEnumerable<int> GetCourseBuyerIds(SqlConnection connection, int productId)
        {
            var result = new List<int>();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
SELECT DISTINCT ao.AccountId
FROM dbo.AccountOrderProduct aop
INNER JOIN dbo.AccountOrder ao ON ao.ID=aop.OrderId
INNER JOIN dbo.Product purchasedProduct ON purchasedProduct.ID=aop.ProductId
LEFT JOIN dbo.Code c ON c.ID=ao.StatusId
WHERE ao.AccountId IS NOT NULL
  AND (c.Label='ORDER_STATUS_SUCCESS' OR ao.StatusId IN (2068,2073))
  AND (aop.ProductId=@ProductId OR ','+REPLACE(ISNULL(purchasedProduct.ProductsId,''),' ','')+',' LIKE '%,'+CONVERT(varchar(20),@ProductId)+',%');";
                command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) result.Add(Convert.ToInt32(reader[0]));
            }
            return result;
        }

        private static int CountCertificates(SqlConnection connection, string search, int? productId)
        {
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
SELECT COUNT(*)
FROM dbo.Certificate ce
LEFT JOIN dbo.Account a ON a.ID=ce.AccountId
WHERE (@ProductId IS NULL OR ce.ProductId=@ProductId)
 AND (@Search=N'' OR ce.CertificateCode LIKE '%'+@Search+'%'
      OR ce.CertificateTitle LIKE N'%'+@Search+N'%'
      OR ce.EnglishFirstName LIKE N'%'+@Search+N'%'
      OR ce.EnglishLastName LIKE N'%'+@Search+N'%'
      OR a.Mobile LIKE N'%'+@Search+N'%');";
                AddListParameters(command, search, productId);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        private static IList<CertificateListItemModel> GetCertificates(SqlConnection connection, string search,
            int? productId, int page, int pageSize)
        {
            var list = new List<CertificateListItemModel>();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
SELECT ce.ID,ce.AccountId,ce.ProductId,ce.EnglishFirstName,ce.EnglishLastName,
 ce.CertificateTitle,ce.CertificateCode,ce.CertificateDate,ce.CreationMode,ce.CreatedDateTime,
 a.Mobile,p.Name ProductName,REPLACE(pic.Url,'SYSTEM_TYPE_PANEL','/panel') PersonalPictureUrl
FROM dbo.Certificate ce
LEFT JOIN dbo.Account a ON a.ID=ce.AccountId
LEFT JOIN dbo.Product p ON p.ID=ce.ProductId
LEFT JOIN dbo.Picture pic ON pic.ID=ce.PersonalPictureId
WHERE (@ProductId IS NULL OR ce.ProductId=@ProductId)
 AND (@Search=N'' OR ce.CertificateCode LIKE '%'+@Search+'%'
      OR ce.CertificateTitle LIKE N'%'+@Search+N'%'
      OR ce.EnglishFirstName LIKE N'%'+@Search+N'%'
      OR ce.EnglishLastName LIKE N'%'+@Search+N'%'
      OR a.Mobile LIKE N'%'+@Search+N'%')
ORDER BY ce.ID DESC
OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY;";
                AddListParameters(command, search, productId);
                command.Parameters.Add("@Skip", SqlDbType.Int).Value = (page - 1) * pageSize;
                command.Parameters.Add("@Take", SqlDbType.Int).Value = pageSize;
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new CertificateListItemModel
                        {
                            ID = Convert.ToInt32(reader["ID"]),
                            AccountId = reader["AccountId"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["AccountId"]),
                            ProductId = reader["ProductId"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["ProductId"]),
                            EnglishFirstName = Convert.ToString(reader["EnglishFirstName"]),
                            EnglishLastName = Convert.ToString(reader["EnglishLastName"]),
                            PersonalPictureUrl = Convert.ToString(reader["PersonalPictureUrl"]),
                            CertificateTitle = Convert.ToString(reader["CertificateTitle"]),
                            CertificateCode = Convert.ToString(reader["CertificateCode"]),
                            CertificateDate = Convert.ToDateTime(reader["CertificateDate"]),
                            CreationMode = Convert.ToByte(reader["CreationMode"]),
                            CreatedDateTime = Convert.ToDateTime(reader["CreatedDateTime"]),
                            Mobile = Convert.ToString(reader["Mobile"]),
                            ProductName = Convert.ToString(reader["ProductName"])
                        });
                    }
                }
            }
            return list;
        }

        private static void AddListParameters(SqlCommand command, string search, int? productId)
        {
            command.Parameters.Add("@Search", SqlDbType.NVarChar, 300).Value = (search ?? string.Empty).Trim();
            command.Parameters.Add("@ProductId", SqlDbType.Int).Value = DbValue(productId);
        }

        private IEnumerable<SelectListItem> GetProducts(int? selectedId)
        {
            return new SelectList(_context.Product.Search(typeId: "2", IsHidden: true,
                order: Enum_ProductOrder.NEW, pageSize: 10000), "ID", "Name", selectedId);
        }

        private int? CurrentSiteUserId()
        {
            var user = _context.SiteUser.GetCurrentUser();
            return user == null ? (int?)null : user.ID;
        }

        private void CheckPermission(Enum_Permission permission)
        {
            _context.Permission.CheckPagePermission(_context.SiteUser.GetCurrentUser(), permission);
        }

        private string JoinModelErrors()
        {
            return string.Join("<br/>", ModelState.Values.SelectMany(x => x.Errors)
                .Select(x => string.IsNullOrWhiteSpace(x.ErrorMessage) ? "اطلاعات واردشده معتبر نیست." : x.ErrorMessage));
        }

        private static string FriendlyError(Exception exception)
        {
            var sqlException = exception as SqlException ?? exception.InnerException as SqlException;
            if (sqlException != null && (sqlException.Number == 2601 || sqlException.Number == 2627))
                return "کد گواهی تکراری است؛ دوباره تلاش کنید.";
            return exception is InvalidOperationException ? exception.Message : "ثبت گواهینامه انجام نشد: " + exception.Message;
        }

        private static string NormalizeCode(string value)
        {
            return (value ?? string.Empty).Trim().ToUpperInvariant();
        }

        private static bool IsValidCode(string code)
        {
            return Regex.IsMatch(code ?? string.Empty, "^[A-Z0-9]{10}$") &&
                   Regex.IsMatch(code, "[A-Z]") && Regex.IsMatch(code, "[0-9]");
        }

        private static string GenerateUniqueCode(SqlConnection connection, SqlTransaction transaction)
        {
            for (var attempt = 0; attempt < 30; attempt++)
            {
                var chars = new char[10];
                using (var rng = new RNGCryptoServiceProvider())
                {
                    chars[0] = CodeLetters[RandomIndex(rng, CodeLetters.Length)];
                    chars[1] = CodeDigits[RandomIndex(rng, CodeDigits.Length)];
                    for (var i = 2; i < chars.Length; i++)
                        chars[i] = CodeCharacters[RandomIndex(rng, CodeCharacters.Length)];
                    for (var i = chars.Length - 1; i > 0; i--)
                    {
                        var j = RandomIndex(rng, i + 1);
                        var temp = chars[i];
                        chars[i] = chars[j];
                        chars[j] = temp;
                    }
                }
                var code = new string(chars);
                if (!CodeExists(connection, transaction, code)) return code;
            }
            throw new InvalidOperationException("تولید کد یکتای گواهی ممکن نشد؛ دوباره تلاش کنید.");
        }

        private static int RandomIndex(RandomNumberGenerator rng, int maxExclusive)
        {
            var bytes = new byte[4];
            rng.GetBytes(bytes);
            return (int)(BitConverter.ToUInt32(bytes, 0) % (uint)maxExclusive);
        }

        private static bool CodeExists(SqlConnection connection, SqlTransaction transaction, string code)
        {
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = "SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.Certificate WHERE CertificateCode=@Code) THEN 1 ELSE 0 END";
                command.Parameters.Add("@Code", SqlDbType.VarChar, 10).Value = code;
                return Convert.ToBoolean(command.ExecuteScalar());
            }
        }

        private static object DbValue(object value)
        {
            return value ?? DBNull.Value;
        }

        private static SqlConnection CreateSqlConnection()
        {
            var setting = ConfigurationManager.ConnectionStrings["DatabaseEntities"];
            if (setting == null)
                throw new ConfigurationErrorsException("Connection string 'DatabaseEntities' was not found.");
            var entityBuilder = new EntityConnectionStringBuilder(setting.ConnectionString);
            return new SqlConnection(entityBuilder.ProviderConnectionString);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _context.Dispose();
            base.Dispose(disposing);
        }
    }
}
