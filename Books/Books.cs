using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace LibraryAPI
{
    public class Book
    {
        [Required(ErrorMessage = "Название книги обязательно")]
        [StringLength(200, MinimumLength = 1, ErrorMessage = "Название должно содержать от 1 до 200 символов")]
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [Required(ErrorMessage = "Автор обязателен")]
        [StringLength(150, MinimumLength = 1, ErrorMessage = "Имя автора должно содержать от 1 до 150 символов")]
        [JsonPropertyName("author")]
        public string? Author { get; set; }

        [Required(ErrorMessage = "Год издания обязателен")]
        [Range(1900, 2100, ErrorMessage = "Год издания должен быть между 1900 и 2100")]
        [JsonPropertyName("year")]
        public Int32? Year { get; set; }

        [Required(ErrorMessage = "Жанр обязателен")]
        [StringLength(60, MinimumLength = 1, ErrorMessage = "Жанр должен содержать от 1 до 60 символов")]
        [JsonPropertyName("genre")]
        public string? Genre { get; set; }

        [Required(ErrorMessage = "ISBN обязателен")]
        [RegularExpression(@"^(?:\d[-\s]?){9}[\dXx]$|^(?:\d[-\s]?){13}$",
            ErrorMessage = "ISBN должен содержать 10 или 13 цифр; допускаются дефисы и пробелы")]
        [JsonPropertyName("ISBN")]
        public string? ISBN { get; set; }
    }

    public class BookPut : Book
    {
        [JsonPropertyName("ID")]
        public Int32? ID { get; set; }

        [JsonPropertyName("available")]
        public Boolean? Available { get; set; }
    }

    public class BookPage
    {
        [JsonPropertyName("items")]
        public List<BookPut>? Items { get; set; }

        [JsonPropertyName("page")]
        public Int32 Page { get; set; }

        [JsonPropertyName("pageSize")]
        public Int32 PageSize { get; set; }

        [JsonPropertyName("total")]
        public Int32 Total { get; set; }

        [JsonPropertyName("totalPages")]
        public Int32 TotalPages { get; set; }
    }
}
