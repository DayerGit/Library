using LibraryAPI.Books;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using System.ComponentModel.DataAnnotations;

namespace LibraryAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class BooksController : ControllerBase
    {
        private readonly BookWorker _bookWorker;

        public BooksController(BookWorker bookWorker)
        {
            this._bookWorker = bookWorker;
        }

        /// <summary>Получить список книг</summary>
        /// <param name="search">Поиск по названию или автору (без учёта регистра)</param>
        /// <param name="title">Поиск по названию</param>
        /// <param name="author">Поиск по автору</param>
        /// <param name="genre">Фильтр по жанру</param>
        /// <param name="year">Фильтр по году издания</param>
        /// <param name="page">Номер страницы, начиная с 1</param>
        /// <param name="pageSize">Количество книг на странице</param>
        [HttpGet]
        [ProducesResponseType(typeof(BookPage), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [Authorize(Roles = "Worker,Reader")]
        public async Task<ActionResult<BookPage>> Get(
            [FromQuery] string? search,
            [FromQuery] string? title,
            [FromQuery] string? author,
            [FromQuery] string? genre,
            [FromQuery] Int32? year,
            [FromQuery, Range(1, Int32.MaxValue)] Int32 page = 1,
            [FromQuery, Range(1, 100)] Int32 pageSize = 10)
        {
            var result = await this._bookWorker.GetPage(search, title, author, genre, year, page, pageSize);
            return Ok(result);
        }

        /// <summary>Получить книгу по ID</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(BookPut), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Worker,Reader")]
        public async Task<ActionResult<BookPut>> GetById(Int32 id)
        {
            var res = await this._bookWorker.GetByID(id);
            if (res is null)
                return NotFound();

            return Ok(res);
        }

        /// <summary>Добавить книгу</summary>
        [HttpPost]
        [ProducesResponseType(typeof(BookPut), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [Authorize(Roles = "Worker")]
        public async Task<ActionResult<BookPut>> Post([FromBody] Book book)
        {
            try
            {
                var id = await this._bookWorker.Post(book);
                var created = await this._bookWorker.GetByID(id);

                return CreatedAtAction(nameof(GetById), new { id }, created);
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                return Conflict(new { message = "Книга с таким ISBN уже существует" });
            }
        }

        /// <summary>Изменить данные книги</summary>
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(BookPut), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [Authorize(Roles = "Worker")]
        public async Task<ActionResult<BookPut>> Put(Int32 id, [FromBody] Book book)
        {
            var bookPut = new BookPut
            {
                ID = id,
                Title = book.Title,
                Author = book.Author,
                Year = book.Year,
                Genre = book.Genre,
                ISBN = book.ISBN
            };

            try
            {
                var updated = await this._bookWorker.Put(bookPut);
                if (!updated)
                    return NotFound();

                var res = await this._bookWorker.GetByID(id);
                return Ok(res);
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                return Conflict(new { message = "Книга с таким ISBN уже существует" });
            }
        }

        /// <summary>Удалить книгу</summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [Authorize(Roles = "Worker")]
        public async Task<IActionResult> DeleteById(Int32 id)
        {
            try
            {
                var res = await this._bookWorker.DeleteByID(id);
                if (!res)
                    return NotFound();

                return NoContent();
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                return Conflict(new { message = "Нельзя удалить книгу, пока она выдана!" });
            }
        }
    }
}
