using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RaceDay.Models;
using RaceDay.Auth;
using RaceDay.Data;
using RaceDay.Dtos;

namespace RaceDay.Controllers
{
    /* Registration, login and logout. */
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _db;
        /* Pattern taken from Novashnee Gounder's PROG6212 Authentication sample (AuthController) */
        private readonly PasswordHasher<AppUser> _hasher = new();

        public AuthController(AppDbContext db)
        {
            _db = db;
        }

        /** <summary>Registers a new account as an Organiser or a Participant. The password is hashed before it is stored and is never returned.</summary> */
        [HttpPost("register")]
        [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            /* Check if Email is Already Taken
               Return appropriate message if so */
            bool emailTaken = await _db.Users.AnyAsync(u => u.Email == request.Email);
            if (emailTaken)
            {
                return Conflict(new { message = "That email is already registered!" });
            }

            var user = new AppUser
            {
                FullName = request.FullName,
                DateOfBirth = request.DateOfBirth,
                Email = request.Email,
                Role = request.Role,
                PhoneNumber = request.PhoneNumber
            };

            /* Hash the password so the plain text is never stored */
            user.PasswordHash = _hasher.HashPassword(user, request.Password);

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            /* The profile response never includes the password */
            var response = new UserProfileResponse
            {
                UserId = user.UserId,
                FullName = user.FullName,
                DateOfBirth = user.DateOfBirth,
                Email = user.Email,
                Role = user.Role,
                PhoneNumber= user.PhoneNumber,
                ProfilePictureUrl = user.ProfilePictureUrl,
                CreatedAt = user.CreatedAt,
            };
            return StatusCode(StatusCodes.Status201Created, response);
        }


        /** <summary>Logs in and starts a session that stores the user id and role</summary> */
        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            /* Look up the user by email */
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);

            if (user == null)
            {
                return Unauthorized();
            }

            var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            /* Remember this user in the session (id and role) */
            HttpContext.Session.SetInt32(SessionKeys.UserId, user.UserId);
            HttpContext.Session.SetString(SessionKeys.Role, user.Role);

            return Ok(new AuthResponse
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Role = user.Role
            });

        }

        /** <summary>Ends the current session</summary> */
        [HttpPost("logout")]
        [SessionAuthorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return Ok(new { message = "Logged out." });
        }

    }
}
