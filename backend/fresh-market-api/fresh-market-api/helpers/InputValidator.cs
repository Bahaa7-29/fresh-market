using System.Text.RegularExpressions;

namespace fresh_market_api.helpers
{
    public static class InputValidator
    {
        // يسمح بس بحروف وأرقام و (._-) عشان يمنع رموز الاختراق باليوزرنيم
        private static readonly Regex UsernameRegex = new(@"^[a-zA-Z0-9._-]{3,30}$");

        // 8 خانات على الأقل: حرف كبير + حرف صغير + رقم + رمز خاص (وبمنع < > ' " ;)
        private static readonly Regex PasswordRegex = new(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&#._-])[A-Za-z\d@$!%*?&#._-]{8,64}$");

        private static readonly Regex EmailRegex = new(@"^[^@\s<>'"";]+@[^@\s<>'"";]+\.[^@\s<>'"";]+$");
        private static readonly Regex PhoneRegex = new(@"^[0-9+\-\s]{7,20}$");

        // فحص النصوص العادية عشان نرفض أي كود HTML أو SQL خطير
        private static readonly Regex DangerousCharsRegex = new(@"[<>'""`;]|--");

        public static bool IsValidUsername(string? value) =>
            !string.IsNullOrWhiteSpace(value) && UsernameRegex.IsMatch(value.Trim());

        public static bool IsValidPassword(string? value) =>
            !string.IsNullOrWhiteSpace(value) && PasswordRegex.IsMatch(value);

        public static bool IsValidEmail(string? value) =>
            !string.IsNullOrWhiteSpace(value) && EmailRegex.IsMatch(value.Trim());

        public static bool IsValidPhone(string? value) =>
            !string.IsNullOrWhiteSpace(value) && PhoneRegex.IsMatch(value.Trim());

        public static bool IsSafeText(string? value) =>
            !string.IsNullOrWhiteSpace(value) && !DangerousCharsRegex.IsMatch(value);
    }
}