using System;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BudgetBuddy
{
    public class Conecction
    {
        private readonly string connectionString =
            @"Data Source=ahxeng1101\SQLEXPRESS;Initial Catalog=db_BudgetBuddy;Integrated Security=True;TrustServerCertificate=true;";

        public SqlConnection GetSqlConnection()
        {
            // A new connection each call, so callers can safely dispose it with `using`.
            return new SqlConnection(connectionString);

        }
    }
}
