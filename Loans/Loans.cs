using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace LibraryAPI
{
    public class Loan
    {
        [Required(ErrorMessage = "Идентификатор книги обязателен")]
        [Range(1, Int32.MaxValue, ErrorMessage = "Идентификатор книги должен быть положительным")]
        [JsonPropertyName("bookId")]
        public Int32? BookID { get; set; }

        [Required(ErrorMessage = "ФИО читателя обязательно")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "ФИО читателя должно содержать от 2 до 150 символов")]
        [JsonPropertyName("readerName")]
        public string? ReaderName { get; set; }
    }

    public class LoanPut : Loan
    {
        [JsonPropertyName("ID")]
        public Int32? ID { get; set; }

        [JsonPropertyName("issuedAt")]
        public DateTime? IssuedAt { get; set; }

        [JsonPropertyName("returnedAt")]
        public DateTime? ReturnedAt { get; set; }

        [JsonPropertyName("bookTitle")]
        public string? BookTitle { get; set; }

        [JsonPropertyName("bookAuthor")]
        public string? BookAuthor { get; set; }
    }

    public class LoanPatch
    {
        [JsonPropertyName("returned")]
        public Boolean? Returned { get; set; }
    }

}
