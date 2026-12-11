using System;
using System.Configuration;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;

namespace Cms.Controllers.Api
{
    internal static class CoachingApiSecurity
    {
        public const string HeaderName = "X-Coaching-Token";

        public static bool IsAuthorized(HttpRequestMessage request)
        {
            var expected = ConfigurationManager.AppSettings["CoachingApiToken"];
            if (string.IsNullOrWhiteSpace(expected) || request == null) return false;

            System.Collections.Generic.IEnumerable<string> values;
            if (!request.Headers.TryGetValues(HeaderName, out values)) return false;
            var supplied = values.FirstOrDefault();
            if (string.IsNullOrWhiteSpace(supplied)) return false;

            byte[] expectedHash;
            byte[] suppliedHash;
            using (var sha = SHA256.Create())
            {
                expectedHash = sha.ComputeHash(Encoding.UTF8.GetBytes(expected));
                suppliedHash = sha.ComputeHash(Encoding.UTF8.GetBytes(supplied));
            }

            var difference = 0;
            for (var i = 0; i < expectedHash.Length; i++)
                difference |= expectedHash[i] ^ suppliedHash[i];
            return difference == 0;
        }
    }
}
