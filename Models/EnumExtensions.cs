using System.Text.RegularExpressions;

namespace TimeCrunch.Models
{
    public static class EnumExtensions
    {

        public static string ToDisplay(this Enum value) =>
            Regex.Replace(value.ToString(), "(?<!^)([A-Z])", " $1");
    }
}
