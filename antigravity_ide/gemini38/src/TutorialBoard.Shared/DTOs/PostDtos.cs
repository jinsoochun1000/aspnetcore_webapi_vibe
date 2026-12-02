using System;
using System.ComponentModel.DataAnnotations;

namespace TutorialBoard.Shared.DTOs
{
    public class PostListDto
    {
        public long PostId { get; set; }
        public string Title { get; set; } = string.Empty;
        public long AuthorId { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public int ViewCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class PostDetailDto
    {
        public long PostId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public long AuthorId { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public int ViewCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreatePostRequest
    {
        [Required(ErrorMessage = "제목을 입력해주세요.")]
        [StringLength(200, MinimumLength = 1, ErrorMessage = "제목은 1자 이상 200자 이하로 입력해주세요.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "내용을 입력해주세요.")]
        [StringLength(4000, MinimumLength = 1, ErrorMessage = "내용은 1자 이상 4000자 이하로 입력해주세요.")]
        public string Content { get; set; } = string.Empty;
    }

    public class UpdatePostRequest
    {
        [Required(ErrorMessage = "제목을 입력해주세요.")]
        [StringLength(200, MinimumLength = 1, ErrorMessage = "제목은 1자 이상 200자 이하로 입력해주세요.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "내용을 입력해주세요.")]
        [StringLength(4000, MinimumLength = 1, ErrorMessage = "내용은 1자 이상 4000자 이하로 입력해주세요.")]
        public string Content { get; set; } = string.Empty;
    }
}
