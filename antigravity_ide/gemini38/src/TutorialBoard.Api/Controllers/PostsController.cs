using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorialBoard.Api.Data;
using TutorialBoard.Shared.DTOs;
using TutorialBoard.Shared.Models;

namespace TutorialBoard.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PostsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PostsController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// 게시글 목록 조회 (검색어 지원, 최신순 정렬, 로그인 인증 필수)
        /// </summary>
        [HttpGet]
        [Authorize]
        [ProducesResponseType(typeof(ApiResponse<List<PostListDto>>), 200)]
        [ProducesResponseType(typeof(ApiResponse<List<PostListDto>>), 401)]
        public async Task<IActionResult> GetPosts([FromQuery] string? keyword = null)
        {
            var query = _context.Posts.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var term = keyword.Trim().ToLower();
                query = query.Where(p => p.Title.ToLower().Contains(term) ||
                                         p.Content.ToLower().Contains(term) ||
                                         p.AuthorName.ToLower().Contains(term));
            }

            var list = await query
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PostListDto
                {
                    PostId = p.PostId,
                    Title = p.Title,
                    AuthorId = p.AuthorId,
                    AuthorName = p.AuthorName,
                    ViewCount = p.ViewCount,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt
                })
                .ToListAsync();

            return Ok(ApiResponse<List<PostListDto>>.Ok(list, $"게시글 {list.Count}건을 조회하였습니다."));
        }

        /// <summary>
        /// 게시글 상세 조회 (조회수 1 증가, 로그인 인증 필요)
        /// </summary>
        [HttpGet("{id:long}")]
        [Authorize]
        [ProducesResponseType(typeof(ApiResponse<PostDetailDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<PostDetailDto>), 401)]
        [ProducesResponseType(typeof(ApiResponse<PostDetailDto>), 404)]
        public async Task<IActionResult> GetPostById(long id)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.PostId == id);
            if (post == null)
            {
                return NotFound(ApiResponse<PostDetailDto>.Fail($"ID {id}에 해당하는 게시글을 찾을 수 없습니다."));
            }

            // 조회수 1 증가
            post.ViewCount += 1;
            await _context.SaveChangesAsync();

            var dto = new PostDetailDto
            {
                PostId = post.PostId,
                Title = post.Title,
                Content = post.Content,
                AuthorId = post.AuthorId,
                AuthorName = post.AuthorName,
                ViewCount = post.ViewCount,
                CreatedAt = post.CreatedAt,
                UpdatedAt = post.UpdatedAt
            };

            return Ok(ApiResponse<PostDetailDto>.Ok(dto, "게시글 상세 정보를 조회하였습니다."));
        }

        /// <summary>
        /// 신규 게시글 등록
        /// </summary>
        [HttpPost]
        [Authorize]
        [ProducesResponseType(typeof(ApiResponse<PostDetailDto>), 201)]
        [ProducesResponseType(typeof(ApiResponse<PostDetailDto>), 400)]
        [ProducesResponseType(typeof(ApiResponse<PostDetailDto>), 401)]
        public async Task<IActionResult> CreatePost([FromBody] CreatePostRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<PostDetailDto>.Fail("입력값이 올바르지 않습니다."));
            }

            var (userId, fullName, _) = GetCurrentUserFromClaims();
            if (userId == 0)
            {
                return Unauthorized(ApiResponse<PostDetailDto>.Fail("로그인 인증이 필요합니다."));
            }

            var post = new Post
            {
                Title = request.Title.Trim(),
                Content = request.Content.Trim(),
                AuthorId = userId,
                AuthorName = !string.IsNullOrEmpty(fullName) ? fullName : "사용자",
                ViewCount = 0,
                CreatedAt = DateTime.UtcNow
            };

            _context.Posts.Add(post);
            await _context.SaveChangesAsync();

            var resultDto = new PostDetailDto
            {
                PostId = post.PostId,
                Title = post.Title,
                Content = post.Content,
                AuthorId = post.AuthorId,
                AuthorName = post.AuthorName,
                ViewCount = post.ViewCount,
                CreatedAt = post.CreatedAt,
                UpdatedAt = post.UpdatedAt
            };

            return CreatedAtAction(nameof(GetPostById), new { id = post.PostId },
                ApiResponse<PostDetailDto>.Ok(resultDto, "게시글이 성공적으로 등록되었습니다."));
        }

        /// <summary>
        /// 게시글 수정 (작성자 본인 또는 ADMIN 권한 필요, 로그인 필수)
        /// </summary>
        [HttpPut("{id:long}")]
        [Authorize]
        [ProducesResponseType(typeof(ApiResponse<PostDetailDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<PostDetailDto>), 400)]
        [ProducesResponseType(typeof(ApiResponse<PostDetailDto>), 401)]
        [ProducesResponseType(typeof(ApiResponse<PostDetailDto>), 403)]
        [ProducesResponseType(typeof(ApiResponse<PostDetailDto>), 404)]
        public async Task<IActionResult> UpdatePost(long id, [FromBody] UpdatePostRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<PostDetailDto>.Fail("입력값이 올바르지 않습니다."));
            }

            var (userId, _, role) = GetCurrentUserFromClaims();
            if (userId == 0)
            {
                return Unauthorized(ApiResponse<PostDetailDto>.Fail("로그인 인증이 필요합니다."));
            }

            var post = await _context.Posts.FirstOrDefaultAsync(p => p.PostId == id);
            if (post == null)
            {
                return NotFound(ApiResponse<PostDetailDto>.Fail($"ID {id}에 해당하는 게시글을 찾을 수 없습니다."));
            }

            if (post.AuthorId != userId && !string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase))
            {
                return StatusCode(403, ApiResponse<PostDetailDto>.Fail("본인이 작성한 글 또는 관리자만 수정할 수 있습니다."));
            }

            post.Title = request.Title.Trim();
            post.Content = request.Content.Trim();
            post.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var resultDto = new PostDetailDto
            {
                PostId = post.PostId,
                Title = post.Title,
                Content = post.Content,
                AuthorId = post.AuthorId,
                AuthorName = post.AuthorName,
                ViewCount = post.ViewCount,
                CreatedAt = post.CreatedAt,
                UpdatedAt = post.UpdatedAt
            };

            return Ok(ApiResponse<PostDetailDto>.Ok(resultDto, "게시글이 성공적으로 수정되었습니다."));
        }

        /// <summary>
        /// 게시글 삭제 (작성자 본인 또는 ADMIN 권한 필요, 로그인 필수)
        /// </summary>
        [HttpDelete("{id:long}")]
        [Authorize]
        [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
        [ProducesResponseType(typeof(ApiResponse<bool>), 401)]
        [ProducesResponseType(typeof(ApiResponse<bool>), 403)]
        [ProducesResponseType(typeof(ApiResponse<bool>), 404)]
        public async Task<IActionResult> DeletePost(long id)
        {
            var (userId, _, role) = GetCurrentUserFromClaims();
            if (userId == 0)
            {
                return Unauthorized(ApiResponse<bool>.Fail("로그인 인증이 필요합니다."));
            }

            var post = await _context.Posts.FirstOrDefaultAsync(p => p.PostId == id);
            if (post == null)
            {
                return NotFound(ApiResponse<bool>.Fail($"ID {id}에 해당하는 게시글을 찾을 수 없습니다."));
            }

            if (post.AuthorId != userId && !string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase))
            {
                return StatusCode(403, ApiResponse<bool>.Fail("본인이 작성한 글 또는 관리자만 삭제할 수 있습니다."));
            }

            _context.Posts.Remove(post);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse<bool>.Ok(true, "게시글이 성공적으로 삭제되었습니다."));
        }

        private (long UserId, string FullName, string Role) GetCurrentUserFromClaims()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var fullName = User.FindFirst(ClaimTypes.GivenName)?.Value ?? string.Empty;
            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;

            long.TryParse(userIdStr, out var userId);
            return (userId, fullName, role);
        }
    }
}
