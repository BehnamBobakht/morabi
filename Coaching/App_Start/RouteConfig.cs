using System.Web.Mvc;
using System.Web.Routing;

namespace Coaching
{
    public static class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            routes.MapRoute(
                name: "CoachingAbout",
                url: "about",
                defaults: new { controller = "CoachingContent", action = "About" }
            );

            routes.MapRoute(
                name: "CoachingCourses",
                url: "courses",
                defaults: new { controller = "CoachingContent", action = "Courses" }
            );

            routes.MapRoute(
                name: "CoachingCourseDetails",
                url: "courses/{id}",
                defaults: new { controller = "CoachingContent", action = "Details" },
                constraints: new { id = @"\d+" }
            );

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "CoachingContent", action = "Index", id = UrlParameter.Optional }
            );
        }
    }
}
