using Microsoft.Data.Sqlite;

namespace LibraryAPI
{
    public abstract class DataBaseWorker<T, S> : IDataBaseWorker<T, S>
    {
        protected readonly string _databasePath;

        public DataBaseWorker(string databasePath)
        {
            this._databasePath = databasePath;
        }

        protected async Task<SqliteConnection> CreateConnectionAsync()
        {
            var connection = new SqliteConnection($"Data Source={this._databasePath};Foreign Keys=True");
            await connection.OpenAsync();

            // SQLite не умеет в регистронезависимый поиск по кириллице — добавляем свой
            connection.CreateCollation("NOCASE_UNICODE",
                (x, y) => String.Compare(x, y, StringComparison.OrdinalIgnoreCase));

            connection.CreateFunction<String?, String?, Boolean>("contains_ci", (text, value) =>
                !String.IsNullOrEmpty(text) &&
                !String.IsNullOrEmpty(value) &&
                text.Contains(value, StringComparison.OrdinalIgnoreCase));

            return connection;
        }

        public abstract Task<bool> DeleteByID(int id);
        public abstract Task<IEnumerable<T>> Get();
        public abstract Task<T?> GetByID(int id);
        public abstract Task<int> Post(T obj);
        public abstract Task<bool> Put(S obj);
    }
}
