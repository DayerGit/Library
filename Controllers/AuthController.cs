using LibraryAPI.Books;
using LibraryAPI.User;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace LibraryAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly UserWorker _userWorker;

        public AuthController(IConfiguration config, UserWorker userWorker)
        {
            this._config = config;
            this._userWorker = userWorker;
        }

        public record LoginRequest(string Username, string Password);

        /// <summary>Метод авторизации</summary>
        [HttpPost("login")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var UserRole = await this._userWorker.GetRoleForUserAsync(request.Username, request.Password);
            if (String.IsNullOrEmpty(UserRole))
                return Unauthorized(new { message = "Неверный логин или пароль" });

            var claims = new[]
            {
                new Claim(ClaimTypes.Role, UserRole)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(int.Parse(_config["Jwt:ExpireMinutes"])),
                signingCredentials: creds);

            return Ok(new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                expires = token.ValidTo
            });
        }
    }
}