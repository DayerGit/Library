using LibraryAPI.Loans;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace LibraryAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class LoansController : ControllerBase
    {
        private readonly LoanWorker _loanWorker;

        public LoansController(LoanWorker loanWorker)
        {
            this._loanWorker = loanWorker;
        }

        /// <summary>Получить список выдач книг</summary>
        /// <param name="bookId">Фильтр по ID книги</param>
        /// <param name="returned">Возвращена ли?</param>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<LoanPut>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [Authorize(Roles = "Worker")]
        public async Task<ActionResult<IEnumerable<LoanPut>>> Get(
            [FromQuery, Range(1, Int32.MaxValue)] Int32? bookId,
            [FromQuery] Boolean? returned)
        {
            return Ok(await this._loanWorker.Get(bookId, returned));
        }

        /// <summary>Получить выдачу по ID</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(LoanPut), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Worker")]
        public async Task<ActionResult<LoanPut>> GetById(Int32 id)
        {
            var res = await this._loanWorker.GetByID(id) as LoanPut;
            if (res is null)
                return NotFound();

            return Ok(res);
        }

        /// <summary>Выдать книгу читателю</summary>
        [HttpPost]
        [ProducesResponseType(typeof(LoanPut), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [Authorize(Roles = "Worker")]
        public async Task<ActionResult<LoanPut>> Post([FromBody] Loan loan)
        {
            try
            {
                var id = await this._loanWorker.Post(loan);
                var created = await this._loanWorker.GetByID(id) as LoanPut;

                return CreatedAtAction(nameof(GetById), new { id }, created);
            }
            catch (BookNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (BookAlreadyLoanedException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        /// <summary>Отметить книгу как возвращённую</summary>
        [HttpPatch("{id:int}")]
        [ProducesResponseType(typeof(LoanPut), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [Authorize(Roles = "Worker")]
        public async Task<ActionResult<LoanPut>> Patch(Int32 id, [FromBody] LoanPatch patch)
        {
            if (patch.Returned != true)
            {
                return BadRequest(new { message = "Укажите returned == true для возврата книги" });
            }

            try
            {
                var res = await this._loanWorker.Patch(id, patch);
                if (res is null)
                    return NotFound();

                return Ok(res);
            }
            catch (LoanAlreadyReturnedException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }
        

        /// <summary>Удалить запись о выдаче</summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Worker")]
        public async Task<IActionResult> DeleteById(Int32 id)
        {
            var res = await this._loanWorker.DeleteByID(id);
            if (!res)
                return NotFound();

            return NoContent();
        }
    }
}
