using DataLayer.Api;
using System;
using System.Configuration;
using System.Data;
using System.Data.Entity.Core.EntityClient;
using System.Data.SqlClient;
using System.Web.Http;

namespace Cms.Controllers.Api
{
    [RoutePrefix("cpr/coaching-content")]
    public class CoachingContentController : ApiController
    {
        [HttpGet]
        [Route("")]
        public ApiResult List(byte? categoryId = null, string search = null, int pageIndex = 1, int pageSize = 20)
        {
            if (!CoachingApiSecurity.IsAuthorized(Request)) return ApiResponse.CreateInvalidKeyResult();
            if (categoryId.HasValue && (categoryId.Value < 1 || categoryId.Value > 6))
                return CreateError("دسته‌بندی باید یکی از مقادیر ۱ تا ۶ باشد.");

            pageIndex = Math.Max(1, pageIndex);
            pageSize = Math.Max(1, Math.Min(100, pageSize));

            try
            {
                var result = new ApiPagedList<CoachingContentApiItem>
                {
                    PageIndex = pageIndex,
                    PageSize = pageSize
                };

                using (var connection = CreateSqlConnection())
                {
                    connection.Open();
                    result.TotalCount = Count(connection, categoryId, search);
                    result.Items = ReadList(connection, categoryId, search, pageIndex, pageSize);
                }
                return ApiResponse.CreateSuccessResult(result);
            }
            catch (Exception exception)
            {
                return CreateSafeException(exception, "دریافت لیست محتوای کوچینگ انجام نشد.");
            }
        }

        [HttpGet]
        [Route("{id:int}")]
        public ApiResult Detail(int id)
        {
            if (!CoachingApiSecurity.IsAuthorized(Request)) return ApiResponse.CreateInvalidKeyResult();
            if (id <= 0) return CreateError("شناسه محتوا معتبر نیست.");

            try
            {
                using (var connection = CreateSqlConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
SELECT TOP (1)
       cc.ID,cc.PictureId,cc.CategoryId,cc.Title,
       cc.ShortDescription,cc.LongDescription,
       cc.CreateDateTime,cc.UpdateDateTime,
       REPLACE(pic.Url,'SYSTEM_TYPE_PANEL','/panel') PictureUrl
FROM dbo.CoachingContent cc
LEFT JOIN dbo.Picture pic ON pic.ID=cc.PictureId
WHERE cc.ID=@ID;";
                    command.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        if (!reader.Read()) return CreateError("محتوا پیدا نشد.");
                        return ApiResponse.CreateSuccessResult(ReadItem(reader, true));
                    }
                }
            }
            catch (Exception exception)
            {
                return CreateSafeException(exception, "دریافت محتوای کوچینگ انجام نشد.");
            }
        }

        private static int Count(SqlConnection connection, byte? categoryId, string search)
        {
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
SELECT COUNT(*)
FROM dbo.CoachingContent cc
WHERE (@CategoryId IS NULL OR cc.CategoryId=@CategoryId)
  AND (@Search=N'' OR cc.Title LIKE N'%'+@Search+N'%'
       OR cc.ShortDescription LIKE N'%'+@Search+N'%');";
                AddListParameters(command, categoryId, search);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        private System.Collections.Generic.IList<CoachingContentApiItem> ReadList(
            SqlConnection connection, byte? categoryId, string search, int pageIndex, int pageSize)
        {
            var items = new System.Collections.Generic.List<CoachingContentApiItem>();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
SELECT cc.ID,cc.PictureId,cc.CategoryId,cc.Title,
       cc.ShortDescription,CAST(NULL AS nvarchar(max)) LongDescription,
       cc.CreateDateTime,cc.UpdateDateTime,
       REPLACE(pic.Url,'SYSTEM_TYPE_PANEL','/panel') PictureUrl
FROM dbo.CoachingContent cc
LEFT JOIN dbo.Picture pic ON pic.ID=cc.PictureId
WHERE (@CategoryId IS NULL OR cc.CategoryId=@CategoryId)
  AND (@Search=N'' OR cc.Title LIKE N'%'+@Search+N'%'
       OR cc.ShortDescription LIKE N'%'+@Search+N'%')
ORDER BY cc.ID DESC
OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY;";
                AddListParameters(command, categoryId, search);
                command.Parameters.Add("@Skip", SqlDbType.Int).Value = (pageIndex - 1) * pageSize;
                command.Parameters.Add("@Take", SqlDbType.Int).Value = pageSize;
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) items.Add(ReadItem(reader, false));
            }
            return items;
        }

        private CoachingContentApiItem ReadItem(SqlDataReader reader, bool includeLongDescription)
        {
            return new CoachingContentApiItem
            {
                Id = Convert.ToInt32(reader["ID"]),
                PictureId = reader["PictureId"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["PictureId"]),
                PictureUrl = MakeAbsoluteUrl(Convert.ToString(reader["PictureUrl"])),
                CategoryId = Convert.ToByte(reader["CategoryId"]),
                Title = Convert.ToString(reader["Title"]),
                ShortDescription = Convert.ToString(reader["ShortDescription"]),
                LongDescription = includeLongDescription ? Convert.ToString(reader["LongDescription"]) : null,
                CreateDateTime = Convert.ToDateTime(reader["CreateDateTime"]),
                UpdateDateTime = reader["UpdateDateTime"] == DBNull.Value
                    ? (DateTime?)null
                    : Convert.ToDateTime(reader["UpdateDateTime"])
            };
        }

        private static void AddListParameters(SqlCommand command, byte? categoryId, string search)
        {
            command.Parameters.Add("@CategoryId", SqlDbType.TinyInt).Value = categoryId.HasValue
                ? (object)categoryId.Value
                : DBNull.Value;
            command.Parameters.Add("@Search", SqlDbType.NVarChar, 300).Value = (search ?? string.Empty).Trim();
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
                message = "جدول محتوای کوچینگ هنوز در دیتابیس ایجاد نشده است.";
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
