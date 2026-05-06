using Backend.Data;
using Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _config;

        public AuthController(AppDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }


        [HttpPost("register")]
        public IActionResult Register([FromBody] LoginDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest("Invalid data");

            var existing = _context.Admins.FirstOrDefault(a => a.Email == dto.Email);

            if (existing != null)
                return BadRequest("User already exists");

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var admin = new Admin
            {
                Email = dto.Email,
                PasswordHash = hashedPassword,
                Name = "Admin",
                Role = "Admin"
            };

            _context.Admins.Add(admin);
            _context.SaveChanges();

            var token = GenerateJwt(admin);

            return Ok(new
            {
                token,
                email = admin.Email,
                role = admin.Role
            });
        }


        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginDto dto)
        {
            var user = _context.Admins
                .FirstOrDefault(a => a.Email == dto.Email);

            if (user == null)
                return Unauthorized();

            bool isValid;

            try
            {
                isValid = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);
            }
            catch
            {
                return Unauthorized();
            }

            if (!isValid)
                return Unauthorized();

            var token = GenerateJwt(user);

            return Ok(new { token });
        }


        [Authorize]
        [HttpGet("me")]
        public IActionResult GetMe()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userId == null)
            {
                Console.WriteLine("User ID claim not found in token.");
                return Unauthorized();
            }

            var user = _context.Admins.FirstOrDefault(a => a.Id == int.Parse(userId));

            if (user == null)
                return NotFound();

            return Ok(new
            {
                email = user.Email,
                role = user.Role
            });
        }

        private string GenerateJwt(Admin user)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_config["Jwt:Key"]!)
            );

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

    public class LoginDto
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }
}
