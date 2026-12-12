using DataLayer.Base;
using DataLayer.Entities;
using DataLayer.Enumarables;
using Panel.Areas.Content.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.EntityClient;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace Panel.Areas.Content.Controllers
{
    [ValidateInput(false)]
    public class CoachingContentController : Controller
    {
        private readonly UnitOfWork _context = new UnitOfWork();
        private const int PageSize = 30;

        [HttpGet]
        public ActionResult Index(string search = null, byte? categoryId = null, int page = 1)
        {
            CheckPermission(Enum_Permission.Post);
            page = Math.Max(1, page);
            var model = new CoachingContentIndexModel
            {
                Search = search,
                CategoryId = categoryId,
                PageIndex = page,
                PageSize = PageSize
            };

            try
            {
                using (var connection = CreateSqlConnection())
                {
                    connection.Open();
                    using (var countCommand = connection.CreateCommand())
                    {
                        countCommand.CommandText = @"SELECT COUNT(*) FROM dbo.CoachingContent cc
WHERE (@CategoryId IS NULL OR cc.CategoryId=@CategoryId)
  AND (@Search=N'' OR cc.Title LIKE N'%'+@Search+N'%' OR cc.ShortDescription LIKE N'%'+@Search+N'%');";
                        countCommand.Parameters.Add("@CategoryId", SqlDbType.TinyInt).Value = DbValue(categoryId);
                        countCommand.Parameters.Add("@Search", SqlDbType.NVarChar, 300).Value = (search ?? string.Empty).Trim();
                        model.TotalCount = Convert.ToInt32(countCommand.ExecuteScalar());
                    }

                    using (var command = connection.CreateCommand())
                    {
                    command.CommandText = @"
SELECT cc.ID,cc.PictureId,cc.CategoryId,cc.Title,cc.ShortDescription,
       cc.CreateDateTime,cc.UpdateDateTime,
       REPLACE(pic.Url,'SYSTEM_TYPE_PANEL','/panel') PictureUrl
FROM dbo.CoachingContent cc
LEFT JOIN dbo.Picture pic ON pic.ID=cc.PictureId
WHERE (@CategoryId IS NULL OR cc.CategoryId=@CategoryId)
  AND (@Search=N'' OR cc.Title LIKE N'%'+@Search+N'%'
       OR cc.ShortDescription LIKE N'%'+@Search+N'%')
ORDER BY cc.ID DESC
OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY;";
                    command.Parameters.Add("@CategoryId", SqlDbType.TinyInt).Value = DbValue(categoryId);
                    command.Parameters.Add("@Search", SqlDbType.NVarChar, 300).Value = (search ?? string.Empty).Trim();
                    command.Parameters.Add("@Skip", SqlDbType.Int).Value = (page - 1) * PageSize;
                    command.Parameters.Add("@Take", SqlDbType.Int).Value = PageSize;
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read()) model.Items.Add(ReadListItem(reader));
                    }
                    }
                }
            }
            catch (Exception exception)
            {
                ViewBag.Error = FriendlyError(exception);
            }

            ViewBag.Categories = CoachingContentCategories.GetSelectList(categoryId, true);
            return View(model);
        }

        [HttpGet]
        public ActionResult Create()
        {
            CheckPermission(Enum_Permission.Post_New);
            var model = new CoachingContentFormModel
            {
                CategoryId = (byte)CoachingContentCategory.HeldCourses
            };
            FillForm(model.CategoryId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(CoachingContentFormModel model, HttpPostedFileBase pictureFile)
        {
            CheckPermission(Enum_Permission.Post_New);
            NormalizeSlider(model);
            if (!ModelState.IsValid)
            {
                FillForm(model.CategoryId);
                return View(model);
            }

            try
            {
                if (pictureFile != null && pictureFile.ContentLength > 0)
                    model.PictureId = _context.Picture.CreateAndUpload(Enum_Code.SYSTEM_TYPE_PANEL, pictureFile).ID;
                using (var connection = CreateSqlConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
INSERT dbo.CoachingContent
(PictureId,CategoryId,Title,ShortDescription,LongDescription,CreatedBySiteUserId,CreateDateTime,UpdateDateTime)
VALUES
(@PictureId,@CategoryId,@Title,@ShortDescription,@LongDescription,@SiteUserId,SYSDATETIME(),SYSDATETIME());";
                    AddSaveParameters(command, model);
                    command.Parameters.Add("@SiteUserId", SqlDbType.Int).Value = DbValue(CurrentSiteUserId());
                    connection.Open();
                    command.ExecuteNonQuery();
                }

                TempData["CoachingContentSuccess"] = "محتوا با موفقیت ثبت شد.";
                return RedirectToAction("Index");
            }
            catch (Exception exception)
            {
                ModelState.AddModelError(string.Empty, FriendlyError(exception));
                FillForm(model.CategoryId);
                return View(model);
            }
        }

        [HttpGet]
        public ActionResult Edit(int? id)
        {
            CheckPermission(Enum_Permission.Post_Edit);
            if (!id.HasValue) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var model = GetById(id.Value);
            if (model == null) return HttpNotFound();
            FillForm(model.CategoryId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(CoachingContentFormModel model, HttpPostedFileBase pictureFile)
        {
            CheckPermission(Enum_Permission.Post_Edit);
            var current = GetById(model.ID);
            if (current == null) return HttpNotFound();

            NormalizeSlider(model);
            model.PictureId = current.PictureId;
            model.PictureUrl = current.PictureUrl;
            if (pictureFile != null && pictureFile.ContentLength > 0)
                model.PictureId = _context.Picture.CreateAndUpload(Enum_Code.SYSTEM_TYPE_PANEL, pictureFile).ID;

            if (!ModelState.IsValid)
            {
                FillForm(model.CategoryId);
                return View(model);
            }

            try
            {
                using (var connection = CreateSqlConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
UPDATE dbo.CoachingContent
SET PictureId=@PictureId,
    CategoryId=@CategoryId,
    Title=@Title,
    ShortDescription=@ShortDescription,
    LongDescription=@LongDescription,
    UpdateDateTime=SYSDATETIME()
WHERE ID=@ID;";
                    AddSaveParameters(command, model);
                    command.Parameters.Add("@ID", SqlDbType.Int).Value = model.ID;
                    connection.Open();
                    if (command.ExecuteNonQuery() == 0) return HttpNotFound();
                }

                TempData["CoachingContentSuccess"] = "محتوا با موفقیت ویرایش شد.";
                return RedirectToAction("Index");
            }
            catch (Exception exception)
            {
                ModelState.AddModelError(string.Empty, FriendlyError(exception));
                FillForm(model.CategoryId);
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            CheckPermission(Enum_Permission.Post_Delete);
            try
            {
                using (var connection = CreateSqlConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "DELETE dbo.CoachingContent WHERE ID=@ID;";
                    command.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                    connection.Open();
                    command.ExecuteNonQuery();
                }
                TempData["CoachingContentSuccess"] = "محتوا حذف شد.";
            }
            catch (Exception exception)
            {
                TempData["CoachingContentError"] = FriendlyError(exception);
            }
            return RedirectToAction("Index");
        }

        private CoachingContentFormModel GetById(int id)
        {
            using (var connection = CreateSqlConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
SELECT TOP (1) cc.ID,cc.PictureId,cc.CategoryId,cc.Title,
       cc.ShortDescription,cc.LongDescription,
       REPLACE(pic.Url,'SYSTEM_TYPE_PANEL','/panel') PictureUrl
FROM dbo.CoachingContent cc
LEFT JOIN dbo.Picture pic ON pic.ID=cc.PictureId
WHERE cc.ID=@ID;";
                command.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read()) return null;
                    return new CoachingContentFormModel
                    {
                        ID = Convert.ToInt32(reader["ID"]),
                        PictureId = reader["PictureId"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["PictureId"]),
                        CategoryId = Convert.ToByte(reader["CategoryId"]),
                        Title = Convert.ToString(reader["Title"]),
                        ShortDescription = Convert.ToString(reader["ShortDescription"]),
                        LongDescription = Convert.ToString(reader["LongDescription"]),
                        PictureUrl = Convert.ToString(reader["PictureUrl"])
                    };
                }
            }
        }

        private static CoachingContentListItemModel ReadListItem(SqlDataReader reader)
        {
            return new CoachingContentListItemModel
            {
                ID = Convert.ToInt32(reader["ID"]),
                PictureId = reader["PictureId"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["PictureId"]),
                PictureUrl = Convert.ToString(reader["PictureUrl"]),
                CategoryId = Convert.ToByte(reader["CategoryId"]),
                Title = Convert.ToString(reader["Title"]),
                ShortDescription = Convert.ToString(reader["ShortDescription"]),
                CreateDateTime = Convert.ToDateTime(reader["CreateDateTime"]),
                UpdateDateTime = reader["UpdateDateTime"] == DBNull.Value
                    ? (DateTime?)null
                    : Convert.ToDateTime(reader["UpdateDateTime"])
            };
        }

        private static void AddSaveParameters(SqlCommand command, CoachingContentFormModel model)
        {
            command.Parameters.Add("@PictureId", SqlDbType.Int).Value = DbValue(model.PictureId);
            command.Parameters.Add("@CategoryId", SqlDbType.TinyInt).Value = model.CategoryId;
            command.Parameters.Add("@Title", SqlDbType.NVarChar, 300).Value = model.Title.Trim();
            command.Parameters.Add("@ShortDescription", SqlDbType.NVarChar, 1000).Value = DbValue(TrimOrNull(model.ShortDescription));
            command.Parameters.Add("@LongDescription", SqlDbType.NVarChar, -1).Value = DbValue(TrimOrNull(model.LongDescription));
        }

        private static void NormalizeSlider(CoachingContentFormModel model)
        {
            if (model.CategoryId == (byte)CoachingContentCategory.Slider ||
                model.CategoryId == (byte)CoachingContentCategory.MobileSlider)
            {
                model.ShortDescription = null;
                model.LongDescription = null;
            }
        }

        private void FillForm(byte? selected)
        {
            ViewBag.Categories = CoachingContentCategories.GetSelectList(selected, false);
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

        private static string TrimOrNull(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static object DbValue(object value)
        {
            return value ?? DBNull.Value;
        }

        private static string FriendlyError(Exception exception)
        {
            var sqlException = exception as SqlException ?? exception.InnerException as SqlException;
            if (sqlException != null && sqlException.Number == 208)
                return "جدول محتوا هنوز ایجاد نشده است؛ ابتدا فایل 004_CoachingContent.sql را روی دیتابیس اجرا کنید.";
            return "عملیات انجام نشد: " + exception.Message;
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

