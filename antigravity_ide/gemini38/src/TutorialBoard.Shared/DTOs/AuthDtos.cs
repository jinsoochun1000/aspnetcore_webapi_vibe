using System;
using System.ComponentModel.DataAnnotations;

namespace TutorialBoard.Shared.DTOs
{
    public class LoginRequest
    {
        [Required(ErrorMessage = "아이디를 입력해주세요.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "비밀번호를 입력해주세요.")]
        public string Password { get; set; } = string.Empty;
    }

    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public long UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = "USER";
        public DateTime ExpiresAt { get; set; }
    }
}
