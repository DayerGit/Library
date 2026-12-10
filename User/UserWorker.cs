using Dapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;

namespace LibraryAPI.User
{
    public class UserWorker
    {
        private const string SelectSql = @"
            SELECT PasswordHash, Role
            FROM UserWithRoles
            WHERE Username = @Username";

        protected readonly string _databasePath;
        private readonly PasswordHasher<string> _passwordHasher = new();

        public UserWorker(string databasePath)
        {
            this._databasePath = databasePath;
        }

        private async Task<SqliteConnection> CreateConnectionAsync()
        {
            var connection = new SqliteConnection($"Data Source={this._databasePath};Foreign Keys=True");
            await connection.OpenAsync();
            return connection;
        }

        public async Task<string?> GetRoleForUserAsync(string userName, string password)
        {
            if (String.IsNullOrWhiteSpace(userName) || String.IsNullOrWhiteSpace(password))
                return null;

            using var connection = await CreateConnectionAsync();

            var user = await connection.QueryFirstOrDefaultAsync<User>(
                SelectSql,
                new { Username = userName.Trim() }
            );

            if (user is null)
                return null;

            var result = this._passwordHasher.VerifyHashedPassword(
                userName,
                user.PasswordHash,
                password
            );

            return result == PasswordVerificationResult.Failed ? null : user.Role;
        }
    }
}

