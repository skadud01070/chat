using Dapper;

namespace ChatServer.Database
{
    public class DatabaseInitializer
    {
        private readonly ConnectionFactory _connectionFactory;

        public DatabaseInitializer(ConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public void Initialize()
        {
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();

            var scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Database", "Scripts", "InitialSchema.sql");
            
            // For development, if script is not copied to output, look in source
            if (!File.Exists(scriptPath))
            {
                scriptPath = Path.Combine(Directory.GetCurrentDirectory(), "Database", "Scripts", "InitialSchema.sql");
            }

            if (File.Exists(scriptPath))
            {
                var sql = File.ReadAllText(scriptPath);
                connection.Execute(sql);
            }
        }
    }
}
