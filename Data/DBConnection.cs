using System.Configuration;
using MySql.Data.MySqlClient;

namespace Sales.Data
{
    public static class DBConnection
    {
        public static MySqlConnection GetConnection()
        {
            var cs = ConfigurationManager.ConnectionStrings["SalesDB"].ConnectionString;
            return new MySqlConnection(cs);
        }
    }
}
