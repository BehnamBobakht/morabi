using DataLayer.Api;
using System;
using System.Configuration;
using System.Data;
using System.Data.Entity.Core.EntityClient;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.Http;

namespace Cms.Controllers.Api
{
    [RoutePrefix("cpr/certificates")]
    public class CertificateController : ApiController
    {
        [HttpGet]
        [Route("")]
        public ApiResult List(string search = null, int? productId = null, int pageIndex = 1, int pageSize = 20)
        {
            if (!CoachingApiSecurity.IsAuthorized(Request)) return CreateError("دسترسی API معتبر نیست.");
            pageIndex = Math.Max(1, pageIndex);
            pageSize = Math.Max(1, Math.Min(100, pageSize));

            try
            {
                var result = new ApiPagedList<CertificateApiItem>
                {
                    PageIndex = pageIndex,
                    PageSize = pageSize
                };

                using (var connection = CreateSqlConnection())
                {
                    connection.Open();
                    result.TotalCount = Count(connection, search, productId);
                    result.Items = ReadList(connection, search, productId, pageIndex, pageSize);
                }

                return ApiResponse.CreateSuccessResult(result);
            }
            catch (Exception exception)
            {
                return CreateSafeException(exception, "دریافت لیست گواهینامه‌ها انجام نشد.");
            }
        }

        [HttpGet]
        [Route("{id:int}")]
        public ApiResult Detail(int id)
        {
            if (!CoachingApiSecurity.IsAuthorized(Request)) return CreateError("دسترسی API معتبر نیست.");
            if (id <= 0) return CreateError("شناسه گواهینامه معتبر نیست.");

            try
            {
                using (var connection = CreateSqlConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
SELECT TOP (1)
       ce.ID,ce.ProductId,p.Name ProductName,
       ce.EnglishFirstName,ce.EnglishLastName,
       ce.CertificateTitle,ce.CertificateCode,ce.CertificateDate,
       ce.CreationMode,ce.CreatedDateTime,
       REPLACE(pic.Url,'SYSTEM_TYPE_PANEL','/panel') PersonalPictureUrl
FROM dbo.Certificate ce
LEFT JOIN dbo.Product p ON p.ID=ce.ProductId
LEFT JOIN dbo.Picture pic ON pic.ID=ce.PersonalPictureId
WHERE ce.ID=@ID;";
                    command.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        if (!reader.Read()) return CreateError("گواهینامه پیدا نشد.");
                        return ApiResponse.CreateSuccessResult(ReadItem(reader));
                    }
                }
            }
            catch (Exception exception)
            {
                return CreateSafeException(exception, "دریافت گواهینامه انجام نشد.");
            }
        }

        private static int Count(SqlConnection connection, string search, int? productId)
        {
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
SELECT COUNT(*)
FROM dbo.Certificate ce
LEFT JOIN dbo.Product p ON p.ID=ce.ProductId
WHERE (@ProductId IS NULL OR ce.ProductId=@ProductId)
  AND (@Search=N'' OR ce.CertificateCode LIKE '%'+@Search+'%'
       OR ce.CertificateTitle LIKE N'%'+@Search+N'%'
       OR ce.EnglishFirstName LIKE N'%'+@Search+N'%'
       OR ce.EnglishLastName LIKE N'%'+@Search+N'%'
       OR p.Name LIKE N'%'+@Search+N'%');";
                AddListParameters(command, search, productId);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        private System.Collections.Generic.IList<CertificateApiItem> ReadList(
            SqlConnection connection, string search, int? productId, int pageIndex, int pageSize)
        {
            var items = new System.Collections.Generic.List<CertificateApiItem>();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
SELECT ce.ID,ce.ProductId,p.Name ProductName,
       ce.EnglishFirstName,ce.EnglishLastName,
       ce.CertificateTitle,ce.CertificateCode,ce.CertificateDate,
       ce.CreationMode,ce.CreatedDateTime,
       REPLACE(pic.Url,'SYSTEM_TYPE_PANEL','/panel') PersonalPictureUrl
FROM dbo.Certificate ce
LEFT JOIN dbo.Product p ON p.ID=ce.ProductId
LEFT JOIN dbo.Picture pic ON pic.ID=ce.PersonalPictureId
WHERE (@ProductId IS NULL OR ce.ProductId=@ProductId)
  AND (@Search=N'' OR ce.CertificateCode LIKE '%'+@Search+'%'
       OR ce.CertificateTitle LIKE N'%'+@Search+N'%'
       OR ce.EnglishFirstName LIKE N'%'+@Search+N'%'
       OR ce.EnglishLastName LIKE N'%'+@Search+N'%'
       OR p.Name LIKE N'%'+@Search+N'%')
ORDER BY ce.ID DESC
OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY;";
                AddListParameters(command, search, productId);
                command.Parameters.Add("@Skip", SqlDbType.Int).Value = (pageIndex - 1) * pageSize;
                command.Parameters.Add("@Take", SqlDbType.Int).Value = pageSize;
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) items.Add(ReadItem(reader));
            }
            return items;
        }

        private CertificateApiItem ReadItem(SqlDataReader reader)
        {
            return new CertificateApiItem
            {
                Id = Convert.ToInt32(reader["ID"]),
                ProductId = reader["ProductId"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["ProductId"]),
                ProductName = Convert.ToString(reader["ProductName"]),
                EnglishFirstName = Convert.ToString(reader["EnglishFirstName"]),
                EnglishLastName = Convert.ToString(reader["EnglishLastName"]),
                PersonalPictureUrl = MakeAbsoluteUrl(Convert.ToString(reader["PersonalPictureUrl"])),
                CertificateTitle = Convert.ToString(reader["CertificateTitle"]),
                CertificateCode = Convert.ToString(reader["CertificateCode"]),
                CertificateDate = NormalizeCertificateDate(Convert.ToDateTime(reader["CertificateDate"]))
                    .ToString("yyyy/MM/dd", CultureInfo.InvariantCulture),
                CreationMode = Convert.ToByte(reader["CreationMode"]),
                CreatedDateTime = Convert.ToDateTime(reader["CreatedDateTime"])
                    .ToString("yyyy/MM/dd", CultureInfo.InvariantCulture)
            };
        }

        private static void AddListParameters(SqlCommand command, string search, int? productId)
        {
            command.Parameters.Add("@Search", SqlDbType.NVarChar, 300).Value = (search ?? string.Empty).Trim();
            command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId.HasValue
                ? (object)productId.Value
                : DBNull.Value;
        }

        private static DateTime NormalizeCertificateDate(DateTime value)
        {
            if (value.Year <= 2100) return value.Date;
            var calendar = new PersianCalendar();
            return new DateTime(calendar.GetYear(value), calendar.GetMonth(value), calendar.GetDayOfMonth(value));
        }

        private string MakeAbsoluteUrl(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            Uri absolute;
            if (Uri.TryCreate(value, UriKind.Absolute, out absolute)) return absolute.AbsoluteUri;
            return Request.RequestUri.GetLeftPart(UriPartial.Authority).TrimEnd('/') + "/" + value.TrimStart('/');
        }

        private static ApiResult CreateError(string message)
        {
            return new ApiResult { Code = ApiResult.ResponseCode.Error, Message = message };
        }

        private static ApiResult CreateSafeException(Exception exception, string message)
        {
            var sqlException = exception as SqlException ?? exception.InnerException as SqlException;
            if (sqlException != null && sqlException.Number == 208)
                message = "جدول گواهینامه هنوز در دیتابیس ایجاد نشده است.";
            return new ApiResult { Code = ApiResult.ResponseCode.Exception, Message = message };
        }

        private static SqlConnection CreateSqlConnection()
        {
            var setting = ConfigurationManager.ConnectionStrings["DatabaseEntities"];
            if (setting == null)
                throw new ConfigurationErrorsException("Connection string 'DatabaseEntities' was not found.");
            var builder = new EntityConnectionStringBuilder(setting.ConnectionString);
            return new SqlConnection(builder.ProviderConnectionString);
        }
    }
}
