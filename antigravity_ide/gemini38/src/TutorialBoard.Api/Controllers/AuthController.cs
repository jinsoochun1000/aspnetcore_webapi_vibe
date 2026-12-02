using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorialBoard.Api.Data;
using TutorialBoard.Api.Services;
using TutorialBoard.Shared.DTOs;

namespace TutorialBoard.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IJwtService _jwtService;

        public AuthController(AppDbContext context, IJwtService jwtService)
        {
            _context = context;
            _jwtService = jwtService;
        }

        /// <summary>
        /// 로그인 및 JWT 토큰 발급
        /// </summary>
        [HttpPost("login")]
        [ProducesResponseType(typeof(ApiResponse<LoginResponse>), 200)]
        [ProducesResponseType(typeof(ApiResponse<LoginResponse>), 400)]
        [ProducesResponseType(typeof(ApiResponse<LoginResponse>), 401)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<LoginResponse>.Fail("아이디와 비밀번호를 모두 입력해야 합니다."));
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username.ToLower() == request.Username.Trim().ToLower());

            if (user == null)
            {
                return Unauthorized(ApiResponse<LoginResponse>.Fail("존재하지 않는 사용자 계정입니다."));
            }

            if (user.IsActive != 1)
            {
                return Unauthorized(ApiResponse<LoginResponse>.Fail("비활성화되었거나 정지된 계정입니다."));
            }

            if (!PasswordHelper.VerifyPassword(request.Password, user.PasswordHash))
            {
                return Unauthorized(ApiResponse<LoginResponse>.Fail("비밀번호가 일치하지 않습니다."));
            }

            var (token, expiresAt) = _jwtService.GenerateToken(user);

            var responseData = new LoginResponse
            {
                Token = token,
                UserId = user.UserId,
                Username = user.Username,
                FullName = user.FullName,
                Role = user.Role,
                ExpiresAt = expiresAt
            };

            return Ok(ApiResponse<LoginResponse>.Ok(responseData, "로그인에 성공하였습니다."));
        }

        /// <summary>
        /// 현재 로그인된 사용자 정보 확인
        /// </summary>
        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(typeof(ApiResponse<LoginResponse>), 200)]
        public async Task<IActionResult> GetCurrentUser()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(ApiResponse<LoginResponse>.Fail("인증 정보가 유효하지 않습니다."));
            }

            var user = await _context.Users.FindAsync(userId);
            if (user == null || user.IsActive != 1)
            {
                return Unauthorized(ApiResponse<LoginResponse>.Fail("유효하지 않은 계정입니다."));
            }

            var responseData = new LoginResponse
            {
                Token = string.Empty,
                UserId = user.UserId,
                Username = user.Username,
                FullName = user.FullName,
                Role = user.Role,
                ExpiresAt = DateTime.UtcNow
            };

            return Ok(ApiResponse<LoginResponse>.Ok(responseData, "사용자 정보를 조회하였습니다."));
        }
    }
}
