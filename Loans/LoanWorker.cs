using Dapper;
using Microsoft.Data.Sqlite;

namespace LibraryAPI.Loans
{
    public class BookNotFoundException : Exception
    {
        public BookNotFoundException(Int32 id) : base($"Книга с ID {id} не найдена") { }
    }

    public class BookAlreadyLoanedException : Exception
    {
        public BookAlreadyLoanedException(Int32 id) : base($"Книга с ID {id} уже выдана и ещё не возвращена") { }
    }

    public class LoanAlreadyReturnedException : Exception
    {
        public LoanAlreadyReturnedException(Int32 id) : base($"Выдача с ID {id} уже закрыта: книга возвращена") { }
    }

    public class LoanWorker : DataBaseWorker<Loan, LoanPut>
    {
        private const string SelectSql = @"
            SELECT l.ID, l.BookID, l.ReaderName, l.IssuedAt, l.ReturnedAt,
                   b.Title AS BookTitle, b.Author AS BookAuthor
            FROM Loans l
            JOIN Books b ON b.ID = l.BookID";

        public LoanWorker(string databasePath) : base(databasePath) { }

        public override async Task<IEnumerable<Loan>> Get()
        {
            using var connection = await CreateConnectionAsync();
            var result = await connection.QueryAsync<LoanPut>(
                $"{SelectSql} ORDER BY (l.ReturnedAt IS NOT NULL), l.ID DESC");

            return result.ToList();
        }

        public async Task<IEnumerable<LoanPut>> Get(Int32? bookId, Boolean? returned)
        {
            var conditions = new List<string>();
            var parameters = new DynamicParameters();

            if (bookId.HasValue)
            {
                conditions.Add("l.BookID = @BookID");
                parameters.Add("BookID", bookId.Value);
            }

            if (returned.HasValue)
            {
                conditions.Add(returned.Value ? "l.ReturnedAt IS NOT NULL" : "l.ReturnedAt IS NULL");
            }

            var whereSql = conditions.Count > 0 ? $" WHERE {String.Join(" AND ", conditions)}" : "";

            using var connection = await CreateConnectionAsync();
            var result = await connection.QueryAsync<LoanPut>(
                $"{SelectSql}{whereSql} ORDER BY (l.ReturnedAt IS NOT NULL), l.ID DESC", parameters);

            return result.ToList();
        }

        public override async Task<Loan?> GetByID(Int32 ID)
        {
            using var connection = await CreateConnectionAsync();

            return await connection.QueryFirstOrDefaultAsync<LoanPut>(
                $"{SelectSql} WHERE l.ID = @ID",
                new { ID = ID }
            );
        }

        public override async Task<Int32> Post(Loan obj)
        {
            using var connection = await CreateConnectionAsync();

            var bookExists = await connection.ExecuteScalarAsync<Int32>(
                "SELECT COUNT(*) FROM Books WHERE ID = @BookID", new { obj.BookID });

            if (bookExists == 0)
            {
                throw new BookNotFoundException(obj.BookID!.Value);
            }

            var sql = @" INSERT INTO Loans (BookID, ReaderName, IssuedAt, ReturnedAt) 
                         VALUES (@BookID, @ReaderName, @IssuedAt, NULL);
                         SELECT last_insert_rowid();";

            try
            {
                return await connection.QuerySingleAsync<Int32>(sql, new
                {
                    obj.BookID,
                    obj.ReaderName,
                    IssuedAt = DateTime.UtcNow
                });
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                throw new BookAlreadyLoanedException(obj.BookID!.Value);
            }
        }

        public override Task<bool> Put(LoanPut obj)
        {
            throw new NotImplementedException("Полное обновление выдачи не используется");
        }

        public async Task<LoanPut?> Patch(Int32 ID, LoanPatch patch)
        {
            if (patch.Returned != true)
            {
                return await GetByID(ID) as LoanPut;
            }

            using var connection = await CreateConnectionAsync();

            var loan = await connection.QueryFirstOrDefaultAsync<LoanPut>(
                $"{SelectSql} WHERE l.ID = @ID", new { ID = ID });

            if (loan is null)
            {
                return null;
            }

            if (loan.ReturnedAt is not null)
            {
                throw new LoanAlreadyReturnedException(ID);
            }

            var returnedAt = DateTime.UtcNow;
            var result = await connection.ExecuteAsync(
                "UPDATE Loans SET ReturnedAt = @ReturnedAt WHERE ID = @ID AND ReturnedAt IS NULL",
                new { ID = ID, ReturnedAt = returnedAt });

            if (result == 0)
            {
                throw new LoanAlreadyReturnedException(ID);
            }

            loan.ReturnedAt = returnedAt;
            return loan;
        }

        public override async Task<bool> DeleteByID(Int32 ID)
        {
            using var connection = await CreateConnectionAsync();
            var result = await connection.ExecuteAsync("DELETE FROM Loans WHERE ID = @ID", new { ID });

            return result > 0;
        }
    }
}
