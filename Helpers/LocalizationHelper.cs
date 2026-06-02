using System;
using Microsoft.AspNetCore.Http;

namespace UArtFan.Helpers
{
    public static class LocalizationHelper
    {
        public static bool IsUkrainian(HttpContext http)
        {
            var lang = Microsoft.AspNetCore.Http.SessionExtensions.GetString(http.Session, "SelectedLanguage") ?? "EN";
            return string.Equals(lang, "UK", StringComparison.OrdinalIgnoreCase);
        }

        public static string T(HttpContext http, string en, string ua)
        {
            return IsUkrainian(http) ? ua : en;
        }
    }
}
