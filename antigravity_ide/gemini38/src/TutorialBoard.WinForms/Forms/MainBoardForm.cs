using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using TutorialBoard.Shared.DTOs;
using TutorialBoard.WinForms.Services;

namespace TutorialBoard.WinForms.Forms
{
    public class MainBoardForm : Form
    {
        private Label lblUserInfo = null!;
        private TextBox txtSearch = null!;
        private Button btnSearch = null!;
        private Button btnRefresh = null!;
        private Button btnCreate = null!;
        private Button btnDetail = null!;
        private Button btnEdit = null!;
        private Button btnDelete = null!;
        private Button btnLogout = null!;
        private DataGridView dgvPosts = null!;
        private StatusStrip statusStrip = null!;
        private ToolStripStatusLabel lblStatusText = null!;
        private ToolStripStatusLabel lblServerInfo = null!;

        private List<PostListDto> _posts = new List<PostListDto>();

        public MainBoardForm()
        {
            InitializeComponent();
            this.Load += async (s, e) =>
            {
                UpdateUserInfo();
                await LoadPostsAsync();
            };
        }

        private void InitializeComponent()
        {
            this.Text = "ASP.NET Core 10 Web API - 튜토리얼 CRUD 게시판";
            this.Size = new Size(960, 640);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(800, 500);
            this.BackColor = Color.FromArgb(248, 250, 252);
            this.Font = new Font("Malgun Gothic", 9.5F, FontStyle.Regular, GraphicsUnit.Point);

            // 1. 상단 사용자 정보 및 타이틀 헤더 패널
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 65,
                BackColor = Color.FromArgb(30, 41, 59)
            };

            var lblAppTitle = new Label
            {
                Text = "📋 튜토리얼 CRUD 게시판",
                Font = new Font("Malgun Gothic", 13.5F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(20, 18),
                AutoSize = true
            };

            lblUserInfo = new Label
            {
                Text = "사용자 정보 로딩 중...",
                Font = new Font("Malgun Gothic", 9.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(226, 232, 240),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(600, 22),
                AutoSize = true
            };

            btnLogout = new Button
            {
                Text = "로그아웃",
                Font = new Font("Malgun Gothic", 9F, FontStyle.Regular),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(71, 85, 105),
                FlatStyle = FlatStyle.Flat,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(840, 16),
                Width = 85,
                Height = 32,
                Cursor = Cursors.Hand
            };
            btnLogout.FlatAppearance.BorderSize = 0;
            btnLogout.Click += (s, e) => Logout();

            headerPanel.Controls.Add(lblAppTitle);
            headerPanel.Controls.Add(lblUserInfo);
            headerPanel.Controls.Add(btnLogout);
            this.Controls.Add(headerPanel);

            // 2. 툴바 패널 (검색, 새로고침, 신규등록, 상세보기, 수정, 삭제)
            var toolbarPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 55,
                BackColor = Color.White,
                Padding = new Padding(15, 10, 15, 10)
            };

            // 검색창
            txtSearch = new TextBox
            {
                Location = new Point(20, 14),
                Width = 200,
                Font = new Font("Malgun Gothic", 9.5F),
                PlaceholderText = "제목 / 내용 / 작성자 검색"
            };
            txtSearch.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await LoadPostsAsync(txtSearch.Text);
                }
            };

            btnSearch = new Button
            {
                Text = "🔍 검색",
                Location = new Point(228, 12),
                Width = 75,
                Height = 32,
                BackColor = Color.FromArgb(241, 245, 249),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Malgun Gothic", 9F),
                Cursor = Cursors.Hand
            };
            btnSearch.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnSearch.Click += async (s, e) => await LoadPostsAsync(txtSearch.Text);

            btnRefresh = new Button
            {
                Text = "🔄 전체 목록보기",
                Location = new Point(310, 12),
                Width = 115,
                Height = 32,
                BackColor = Color.FromArgb(241, 245, 249),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Malgun Gothic", 9F),
                Cursor = Cursors.Hand
            };
            btnRefresh.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnRefresh.Click += async (s, e) =>
            {
                txtSearch.Clear();
                await LoadPostsAsync();
            };

            // CRUD 동작 버튼들 (우측 정렬)
            btnCreate = new Button
            {
                Text = "✏️ 신규등록",
                Location = new Point(540, 12),
                Width = 95,
                Height = 32,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", 9.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnCreate.FlatAppearance.BorderSize = 0;
            btnCreate.Click += async (s, e) => await OnCreateClickAsync();

            btnDetail = new Button
            {
                Text = "🔍 상세보기",
                Location = new Point(642, 12),
                Width = 95,
                Height = 32,
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", 9F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnDetail.FlatAppearance.BorderSize = 0;
            btnDetail.Click += async (s, e) => await OnDetailClickAsync();

            btnEdit = new Button
            {
                Text = "✏️ 수정",
                Location = new Point(744, 12),
                Width = 85,
                Height = 32,
                BackColor = Color.FromArgb(13, 148, 136),
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", 9F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnEdit.FlatAppearance.BorderSize = 0;
            btnEdit.Click += async (s, e) => await OnEditClickAsync();

            btnDelete = new Button
            {
                Text = "🗑️ 삭제",
                Location = new Point(836, 12),
                Width = 85,
                Height = 32,
                BackColor = Color.FromArgb(220, 38, 38),
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", 9F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnDelete.FlatAppearance.BorderSize = 0;
            btnDelete.Click += async (s, e) => await OnDeleteClickAsync();

            toolbarPanel.Controls.Add(txtSearch);
            toolbarPanel.Controls.Add(btnSearch);
            toolbarPanel.Controls.Add(btnRefresh);
            toolbarPanel.Controls.Add(btnCreate);
            toolbarPanel.Controls.Add(btnDetail);
            toolbarPanel.Controls.Add(btnEdit);
            toolbarPanel.Controls.Add(btnDelete);
            this.Controls.Add(toolbarPanel);

            // 3. 중앙 DataGridView (게시판 목록 표시)
            dgvPosts = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                AutoGenerateColumns = false,
                Font = new Font("Malgun Gothic", 9.5F),
                RowTemplate = { Height = 36 },
                ColumnHeadersHeight = 40,
                EnableHeadersVisualStyles = false
            };

            // 컬럼 헤더 스타일
            dgvPosts.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
            dgvPosts.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            dgvPosts.ColumnHeadersDefaultCellStyle.Font = new Font("Malgun Gothic", 9.5F, FontStyle.Bold);
            dgvPosts.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            // 행 선택 스타일
            dgvPosts.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            dgvPosts.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 41, 59);

            // 컬럼 정의
            var colId = new DataGridViewTextBoxColumn
            {
                DataPropertyName = "PostId",
                HeaderText = "번호",
                Width = 70,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter }
            };

            var colTitle = new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Title",
                HeaderText = "제목",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0) }
            };

            var colAuthor = new DataGridViewTextBoxColumn
            {
                DataPropertyName = "AuthorName",
                HeaderText = "작성자",
                Width = 130,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter }
            };

            var colViews = new DataGridViewTextBoxColumn
            {
                DataPropertyName = "ViewCount",
                HeaderText = "조회수",
                Width = 85,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter }
            };

            var colDate = new DataGridViewTextBoxColumn
            {
                DataPropertyName = "FormattedDate",
                HeaderText = "등록일시",
                Width = 150,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter }
            };

            dgvPosts.Columns.AddRange(colId, colTitle, colAuthor, colViews, colDate);

            // 행 더블클릭 이벤트 (상세보기)
            dgvPosts.CellDoubleClick += async (s, e) =>
            {
                if (e.RowIndex >= 0)
                {
                    await OnDetailClickAsync();
                }
            };

            this.Controls.Add(dgvPosts);

            // 4. 하단 상태 표시줄
            statusStrip = new StatusStrip();
            lblStatusText = new ToolStripStatusLabel { Text = "게시글 목록을 불러오는 중...", Spring = true, TextAlign = ContentAlignment.MiddleLeft };
            lblServerInfo = new ToolStripStatusLabel { Text = $"API 서버: {ApiClient.Instance.BaseUrl}", ForeColor = Color.FromArgb(100, 116, 139) };
            statusStrip.Items.AddRange(new ToolStripItem[] { lblStatusText, lblServerInfo });
            this.Controls.Add(statusStrip);
        }

        private void UpdateUserInfo()
        {
            var user = SessionManager.Instance.CurrentUser;
            if (user != null)
            {
                lblUserInfo.Text = $"👤 {user.FullName} ({user.Username}) [{user.Role}] 님";
            }
        }

        public async Task LoadPostsAsync(string? keyword = null)
        {
            if (!SessionManager.Instance.IsLoggedIn)
            {
                lblStatusText.Text = "로그인이 필요합니다. 로그인 후 게시판 목록을 확인할 수 있습니다.";
                _posts.Clear();
                dgvPosts.DataSource = null;
                return;
            }

            lblStatusText.Text = "게시글 목록을 조회하는 중입니다...";
            var response = await ApiClient.Instance.GetPostsAsync(keyword);

            if (response.Success && response.Data != null)
            {
                _posts = response.Data;

                // DataGridView 바인딩용 익명 뷰 모델 리스트
                var displayList = new List<object>();
                foreach (var p in _posts)
                {
                    displayList.Add(new
                    {
                        p.PostId,
                        p.Title,
                        p.AuthorName,
                        p.ViewCount,
                        FormattedDate = p.CreatedAt.ToString("yyyy-MM-dd HH:mm")
                    });
                }

                dgvPosts.DataSource = null;
                dgvPosts.DataSource = displayList;

                lblStatusText.Text = $"총 {_posts.Count}건의 게시글이 있습니다.";
            }
            else
            {
                lblStatusText.Text = response.Message ?? "목록을 불러오지 못했습니다.";
            }
        }

        private PostListDto? GetSelectedPost()
        {
            if (dgvPosts.SelectedRows.Count == 0) return null;
            int index = dgvPosts.SelectedRows[0].Index;
            if (index >= 0 && index < _posts.Count)
            {
                return _posts[index];
            }
            return null;
        }

        private async Task OnDetailClickAsync()
        {
            if (!SessionManager.Instance.IsLoggedIn)
            {
                MessageBox.Show("게시글 상세 조회는 로그인 이후에 가능합니다.", "로그인 필요", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selected = GetSelectedPost();
            if (selected == null)
            {
                MessageBox.Show("목록에서 상세를 조회할 게시글을 먼저 선택해주세요.", "게시글 선택 안내", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var detailForm = new PostDetailForm(selected.PostId))
            {
                detailForm.ShowDialog(this);
                // 상세조회 시 조회수가 올라가거나 수정/삭제되었을 수 있으므로 목록 재조회
                await LoadPostsAsync(txtSearch.Text);
            }
        }

        private async Task OnCreateClickAsync()
        {
            if (!SessionManager.Instance.IsLoggedIn)
            {
                MessageBox.Show("게시글 작성은 로그인 이후에 가능합니다.", "로그인 필요", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var editForm = new PostEditForm(EditMode.Create))
            {
                if (editForm.ShowDialog(this) == DialogResult.OK)
                {
                    await LoadPostsAsync();
                }
            }
        }

        private async Task OnEditClickAsync()
        {
            if (!SessionManager.Instance.IsLoggedIn)
            {
                MessageBox.Show("게시글 수정은 로그인 이후에만 진입 및 수정이 가능합니다.", "로그인 필요", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selected = GetSelectedPost();
            if (selected == null)
            {
                MessageBox.Show("수정할 게시글을 먼저 선택해주세요.", "게시글 선택 안내", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // 게시글 상세 정보를 가져와서 수정 창 열기
            var detailResponse = await ApiClient.Instance.GetPostByIdAsync(selected.PostId);
            if (!detailResponse.Success || detailResponse.Data == null)
            {
                MessageBox.Show(detailResponse.Message ?? "게시글 정보를 가져오지 못했습니다.", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var post = detailResponse.Data;
            var currentUser = SessionManager.Instance.CurrentUser;
            bool canManage = SessionManager.Instance.IsAdmin || (currentUser != null && currentUser.UserId == post.AuthorId);

            if (!canManage)
            {
                MessageBox.Show("본인이 작성한 글 또는 관리자만 수정할 수 있습니다.", "권한 없음", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var editForm = new PostEditForm(EditMode.Edit, post))
            {
                if (editForm.ShowDialog(this) == DialogResult.OK)
                {
                    await LoadPostsAsync(txtSearch.Text);
                }
            }
        }

        private async Task OnDeleteClickAsync()
        {
            if (!SessionManager.Instance.IsLoggedIn)
            {
                MessageBox.Show("게시글 삭제는 로그인 이후에만 가능합니다.", "로그인 필요", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selected = GetSelectedPost();
            if (selected == null)
            {
                MessageBox.Show("삭제할 게시글을 먼저 선택해주세요.", "게시글 선택 안내", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var currentUser = SessionManager.Instance.CurrentUser;
            bool canManage = SessionManager.Instance.IsAdmin || (currentUser != null && currentUser.UserId == selected.AuthorId);

            if (!canManage)
            {
                MessageBox.Show("본인이 작성한 글 또는 관리자만 삭제할 수 있습니다.", "권한 없음", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 요구사항: "수정, 삭제 창에서 취소 기능 버튼"
            var confirm = MessageBox.Show(
                $"선택하신 게시글 [No. {selected.PostId}: {selected.Title}] 을(를) 정말 삭제하시겠습니까?\n\n삭제를 원치 않으시면 [아니요/취소]를 클릭하세요.",
                "게시글 삭제 확인",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);

            if (confirm != DialogResult.Yes)
            {
                return; // 취소
            }

            var response = await ApiClient.Instance.DeletePostAsync(selected.PostId);
            if (response.Success)
            {
                MessageBox.Show("게시글이 성공적으로 삭제되었습니다.", "삭제 완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await LoadPostsAsync(txtSearch.Text);
            }
            else
            {
                MessageBox.Show(response.Message ?? "게시글 삭제 중 오류가 발생했습니다.", "삭제 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Logout()
        {
            var confirm = MessageBox.Show("로그아웃 하시겠습니까?", "로그아웃 확인", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm == DialogResult.Yes)
            {
                SessionManager.Instance.Logout();
                this.Hide();

                using (var loginForm = new LoginForm())
                {
                    if (loginForm.ShowDialog() == DialogResult.OK)
                    {
                        UpdateUserInfo();
                        this.Show();
                        _ = LoadPostsAsync();
                    }
                    else
                    {
                        this.Close();
                    }
                }
            }
        }
    }
}
