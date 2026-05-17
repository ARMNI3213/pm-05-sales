namespace Sales
{
    public static class AppSession
    {
        public static int    UserId   { get; set; }
        public static string Login    { get; set; }
        public static string FullName { get; set; }
        public static string Role     { get; set; }

        public static bool IsAdmin   => Role == "admin";
        public static bool IsManager => Role == "manager";
        public static bool IsAnalyst => Role == "analyst";

        public static void Clear()
        {
            UserId = 0;
            Login = FullName = Role = null;
        }
    }
}
