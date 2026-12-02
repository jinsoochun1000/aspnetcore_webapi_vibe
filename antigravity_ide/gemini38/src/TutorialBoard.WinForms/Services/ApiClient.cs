using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using TutorialBoard.Shared.DTOs;

namespace TutorialBoard.WinForms.Services
{
    public class ApiClient
    {
        private static ApiClient? _instance;
        public static ApiClient Instance => _instance ??= new ApiClient();

        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions;

        public string BaseUrl { get; private set; } = "http://localhost:5000";

        private ApiClient()
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(BaseUrl),
                Timeout = TimeSpan.FromSeconds(15)
            };
            _httpClient.DefaultRequestHeaders.Accept.Clear();
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
        }

        public void SetBaseUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            BaseUrl = url.TrimEnd('/');
            _httpClient.BaseAddress = new Uri(BaseUrl);
        }

        public void SetAuthToken(string? token)
        {
            if (string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization = null;
            }
            else
            {
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        public async Task<ApiResponse<LoginResponse>> LoginAsync(string username, string password)
        {
            try
            {
                var request = new LoginRequest { Username = username, Password = password };
                var response = await _httpClient.PostAsJsonAsync("/api/auth/login", request);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse<LoginResponse>>(content, _jsonOptions);
                    return result ?? ApiResponse<LoginResponse>.Fail("로그인 응답을 해석할 수 없습니다.");
                }
                else
                {
                    try
                    {
                        var err = JsonSerializer.Deserialize<ApiResponse<LoginResponse>>(content, _jsonOptions);
                        if (err != null && !string.IsNullOrEmpty(err.Message))
                            return err;
                    }
                    catch { }

                    return ApiResponse<LoginResponse>.Fail($"로그인 실패 (상태코드: {(int)response.StatusCode})");
                }
            }
            catch (Exception ex)
            {
                return ApiResponse<LoginResponse>.Fail($"API 서버 연결 실패: {ex.Message}\nWeb API 서버(http://localhost:5000)가 실행 중인지 확인해주세요.");
            }
        }

        public async Task<ApiResponse<List<PostListDto>>> GetPostsAsync(string? keyword = null)
        {
            try
            {
                string url = "/api/posts";
                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    url += $"?keyword={Uri.EscapeDataString(keyword.Trim())}";
                }

                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse<List<PostListDto>>>(content, _jsonOptions);
                    return result ?? ApiResponse<List<PostListDto>>.Fail("목록 응답을 해석할 수 없습니다.");
                }
                else
                {
                    return ApiResponse<List<PostListDto>>.Fail($"목록 조회 실패: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                return ApiResponse<List<PostListDto>>.Fail($"API 서버 통신 오류: {ex.Message}");
            }
        }

        public async Task<ApiResponse<PostDetailDto>> GetPostByIdAsync(long id)
        {
            try
            {
                var response = await _httpClient.GetAsync($"/api/posts/{id}");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse<PostDetailDto>>(content, _jsonOptions);
                    return result ?? ApiResponse<PostDetailDto>.Fail("상세 응답을 해석할 수 없습니다.");
                }
                else
                {
                    return ApiResponse<PostDetailDto>.Fail($"게시글 조회 실패: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                return ApiResponse<PostDetailDto>.Fail($"API 서버 통신 오류: {ex.Message}");
            }
        }

        public async Task<ApiResponse<PostDetailDto>> CreatePostAsync(CreatePostRequest request)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("/api/posts", request);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse<PostDetailDto>>(content, _jsonOptions);
                    return result ?? ApiResponse<PostDetailDto>.Fail("등록 응답을 해석할 수 없습니다.");
                }
                else
                {
                    try
                    {
                        var err = JsonSerializer.Deserialize<ApiResponse<PostDetailDto>>(content, _jsonOptions);
                        if (err != null && !string.IsNullOrEmpty(err.Message))
                            return err;
                    }
                    catch { }

                    return ApiResponse<PostDetailDto>.Fail($"게시글 등록 실패: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                return ApiResponse<PostDetailDto>.Fail($"API 서버 통신 오류: {ex.Message}");
            }
        }

        public async Task<ApiResponse<PostDetailDto>> UpdatePostAsync(long id, UpdatePostRequest request)
        {
            try
            {
                var response = await _httpClient.PutAsJsonAsync($"/api/posts/{id}", request);
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse<PostDetailDto>>(content, _jsonOptions);
                    return result ?? ApiResponse<PostDetailDto>.Fail("수정 응답을 해석할 수 없습니다.");
                }
                else
                {
                    try
                    {
                        var err = JsonSerializer.Deserialize<ApiResponse<PostDetailDto>>(content, _jsonOptions);
                        if (err != null && !string.IsNullOrEmpty(err.Message))
                            return err;
                    }
                    catch { }

                    return ApiResponse<PostDetailDto>.Fail($"게시글 수정 실패: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                return ApiResponse<PostDetailDto>.Fail($"API 서버 통신 오류: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> DeletePostAsync(long id)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"/api/posts/{id}");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<ApiResponse<bool>>(content, _jsonOptions);
                    return result ?? ApiResponse<bool>.Fail("삭제 응답을 해석할 수 없습니다.");
                }
                else
                {
                    try
                    {
                        var err = JsonSerializer.Deserialize<ApiResponse<bool>>(content, _jsonOptions);
                        if (err != null && !string.IsNullOrEmpty(err.Message))
                            return err;
                    }
                    catch { }

                    return ApiResponse<bool>.Fail($"게시글 삭제 실패: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail($"API 서버 통신 오류: {ex.Message}");
            }
        }
    }
}
