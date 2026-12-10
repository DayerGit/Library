using Dapper;
using Microsoft.Data.Sqlite;

namespace LibraryAPI.Books
{
    public class BookWorker : DataBaseWorker<Book, BookPut>
    {
        private const string SelectSql = @"
            SELECT b.ID, b.Title, b.Author, b.Year, b.Genre, b.ISBN,
                   NOT EXISTS (
                       SELECT 1 FROM Loans l WHERE l.BookID = b.ID AND l.ReturnedAt IS NULL
                   ) AS Available
            FROM Books b";

        public BookWorker(string databasePath) : base(databasePath) { }

        public override async Task<IEnumerable<Book>> Get()
        {
            using var connection = await CreateConnectionAsync();
            var result = await connection.QueryAsync<BookPut>($"{SelectSql} ORDER BY b.ID");

            return result.ToList();
        }

        public override async Task<Book?> GetByID(Int32 ID)
        {
            using var connection = await CreateConnectionAsync();

            return await connection.QueryFirstOrDefaultAsync<BookPut>(
                $"{SelectSql} WHERE b.ID = @ID",
                new { ID = ID }
            );
        }

        public async Task<BookPage> GetPage(string? search, string? title, string? author, string? genre,
                                            Int32? year, Int32 page, Int32 pageSize)
        {
            var conditions = new List<string>();
            var parameters = new DynamicParameters();

            if (!String.IsNullOrWhiteSpace(search))
            {
                conditions.Add("(contains_ci(b.Title, @Search) OR contains_ci(b.Author, @Search))");
                parameters.Add("Search", search.Trim());
            }

            if (!String.IsNullOrWhiteSpace(title))
            {
                conditions.Add("contains_ci(b.Title, @Title)");
                parameters.Add("Title", title.Trim());
            }

            if (!String.IsNullOrWhiteSpace(author))
            {
                conditions.Add("contains_ci(b.Author, @Author)");
                parameters.Add("Author", author.Trim());
            }

            if (!String.IsNullOrWhiteSpace(genre))
            {
                conditions.Add("b.Genre = @Genre COLLATE NOCASE_UNICODE");
                parameters.Add("Genre", genre.Trim());
            }

            if (year.HasValue)
            {
                conditions.Add("b.Year = @Year");
                parameters.Add("Year", year.Value);
            }

            var whereSql = conditions.Count > 0 ? $" WHERE {String.Join(" AND ", conditions)}" : "";

            using var connection = await CreateConnectionAsync();

            var total = await connection.ExecuteScalarAsync<Int32>(
                $"SELECT COUNT(*) FROM Books b{whereSql}", parameters);

            parameters.Add("Limit", pageSize);
            parameters.Add("Offset", (page - 1) * pageSize);

            var items = await connection.QueryAsync<BookPut>($"{SelectSql}{whereSql} ORDER BY b.ID LIMIT @Limit OFFSET @Offset", parameters);

            return new BookPage
            {
                Items = items.ToList(),
                Page = page,
                PageSize = pageSize,
                Total = total,
                TotalPages = (Int32)Math.Ceiling(total / (Double)pageSize)
            };
        }

        public override async Task<Int32> Post(Book obj)
        {
            using var connection = await CreateConnectionAsync();
            var sql = @" INSERT INTO Books (Title, Author, Year, Genre, ISBN) 
                         VALUES (@Title, @Author, @Year, @Genre, @ISBN);
                         SELECT last_insert_rowid();";

            var parameters = new
            {
                obj.Title,
                obj.Author,
                obj.Year,
                obj.Genre,
                ISBN = NormalizeIsbn(obj.ISBN)
            };

            return await connection.QuerySingleAsync<Int32>(sql, parameters);
        }

        public override async Task<bool> Put(BookPut obj)
        {
            using var connection = await CreateConnectionAsync();
            var sql = @" UPDATE Books SET Title = @Title, Author = @Author, Year = @Year, 
                                         Genre = @Genre, ISBN = @ISBN
                         WHERE ID = @ID";

            var parameters = new
            {
                obj.ID,
                obj.Title,
                obj.Author,
                obj.Year,
                obj.Genre,
                ISBN = NormalizeIsbn(obj.ISBN)
            };

            var result = await connection.ExecuteAsync(sql, parameters);
            return result > 0;
        }

        public override async Task<bool> DeleteByID(Int32 ID)
        {
            using var connection = await CreateConnectionAsync();
            var result = await connection.ExecuteAsync("DELETE FROM Books WHERE ID = @ID", new { ID });

            return result > 0;
        }

        /// <summary>
        /// Защита от дурака. 
        /// Если пользователи будут вводить один и тот же ISBN, 
        /// но в разном виде - этот метод приведён всё к стандарту 
        /// </summary>
        private static string NormalizeIsbn(string? isbn)
        {
            if (String.IsNullOrWhiteSpace(isbn)) return "";

            return new String(isbn.Where(c => Char.IsDigit(c) || c == 'X' || c == 'x').ToArray()).ToUpperInvariant();
        }
    }
}
