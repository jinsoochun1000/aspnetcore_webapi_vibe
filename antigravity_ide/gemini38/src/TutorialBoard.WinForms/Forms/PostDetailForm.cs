using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using TutorialBoard.Shared.DTOs;
using TutorialBoard.WinForms.Services;

namespace TutorialBoard.WinForms.Forms
{
    public class PostDetailForm : Form
    {
        private readonly long _postId;
        private PostDetailDto? _post;

        private Label lblPostId = null!;
        private Label lblAuthor = null!;
        private Label lblDate = null!;
        private Label lblViews = null!;
        private TextBox txtTitle = null!;
        private TextBox txtContent = null!;

        private Button btnEdit = null!;
        private Button btnDelete = null!;
        private Button btnBackToList = null!;

        public bool DataChanged { get; private set; } = false;

        public PostDetailForm(long postId)
        {
            _postId = postId;
            InitializeComponent();
            this.Load += async (s, e) => await LoadPostDetailAsync();
        }

        private void InitializeComponent()
        {
            this.Text = $"게시글 상세 보기 - No. {_postId}";
            this.Size = new Size(720, 620);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(248, 250, 252);
            this.Font = new Font("Malgun Gothic", 9.5F, FontStyle.Regular, GraphicsUnit.Point);

            // 헤더 패널
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = Color.FromArgb(30, 41, 59)
            };

            var lblHeaderTitle = new Label
            {
                Text = "📄 게시글 상세보기",
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", 13F, FontStyle.Bold),
                Location = new Point(20, 16),
                AutoSize = true
            };
            headerPanel.Controls.Add(lblHeaderTitle);
            this.Controls.Add(headerPanel);

            int startY = 75;
            int marginX = 25;
            int contentWidth = 650;

            // 메타 정보 패널 (글번호, 작성자, 작성일, 조회수)
            var metaPanel = new Panel
            {
                Location = new Point(marginX, startY),
                Size = new Size(contentWidth, 40),
                BackColor = Color.FromArgb(241, 245, 249),
                BorderStyle = BorderStyle.FixedSingle
            };

            lblPostId = new Label
            {
                Text = $"번호: {_postId}",
                Location = new Point(12, 10),
                AutoSize = true,
                Font = new Font("Malgun Gothic", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105)
            };

            lblAuthor = new Label
            {
                Text = "작성자: -",
                Location = new Point(120, 10),
                AutoSize = true,
                ForeColor = Color.FromArgb(51, 65, 85)
            };

            lblDate = new Label
            {
                Text = "작성일: -",
                Location = new Point(310, 10),
                AutoSize = true,
                ForeColor = Color.FromArgb(100, 116, 139)
            };

            lblViews = new Label
            {
                Text = "조회수: -",
                Location = new Point(530, 10),
                AutoSize = true,
                ForeColor = Color.FromArgb(100, 116, 139)
            };

            metaPanel.Controls.Add(lblPostId);
            metaPanel.Controls.Add(lblAuthor);
            metaPanel.Controls.Add(lblDate);
            metaPanel.Controls.Add(lblViews);
            this.Controls.Add(metaPanel);

            // 제목
            var lblTitleLabel = new Label
            {
                Text = "제목",
                Location = new Point(marginX, startY + 52),
                AutoSize = true,
                Font = new Font("Malgun Gothic", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            txtTitle = new TextBox
            {
                Location = new Point(marginX, startY + 75),
                Width = contentWidth,
                ReadOnly = true,
                BackColor = Color.White,
                Font = new Font("Malgun Gothic", 10.5F, FontStyle.Bold)
            };
            this.Controls.Add(lblTitleLabel);
            this.Controls.Add(txtTitle);

            // 내용
            var lblContentLabel = new Label
            {
                Text = "내용",
                Location = new Point(marginX, startY + 115),
                AutoSize = true,
                Font = new Font("Malgun Gothic", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            txtContent = new TextBox
            {
                Location = new Point(marginX, startY + 138),
                Width = contentWidth,
                Height = 270,
                Multiline = true,
                ReadOnly = true,
                BackColor = Color.White,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Malgun Gothic", 10F)
            };
            this.Controls.Add(lblContentLabel);
            this.Controls.Add(txtContent);

            // 하단 버튼 영역 (수정, 삭제, 목록보기)
            int buttonY = startY + 425;

            btnEdit = new Button
            {
                Text = "✏️ 수정",
                Location = new Point(marginX, buttonY),
                Width = 110,
                Height = 40,
                BackColor = Color.FromArgb(13, 148, 136),
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", 10F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnEdit.FlatAppearance.BorderSize = 0;
            btnEdit.Click += async (s, e) => await OnEditClickAsync();

            btnDelete = new Button
            {
                Text = "🗑️ 삭제",
                Location = new Point(marginX + 120, buttonY),
                Width = 110,
                Height = 40,
                BackColor = Color.FromArgb(220, 38, 38),
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", 10F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnDelete.FlatAppearance.BorderSize = 0;
            btnDelete.Click += async (s, e) => await OnDeleteClickAsync();

            btnBackToList = new Button
            {
                Text = "📋 목록보기",
                Location = new Point(marginX + contentWidth - 130, buttonY),
                Width = 130,
                Height = 40,
                BackColor = Color.FromArgb(71, 85, 105),
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", 10F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnBackToList.FlatAppearance.BorderSize = 0;
            btnBackToList.Click += (s, e) =>
            {
                this.DialogResult = DataChanged ? DialogResult.OK : DialogResult.Cancel;
                this.Close();
            };

            this.Controls.Add(btnEdit);
            this.Controls.Add(btnDelete);
            this.Controls.Add(btnBackToList);
            this.CancelButton = btnBackToList;
        }

        private async Task LoadPostDetailAsync()
        {
            var response = await ApiClient.Instance.GetPostByIdAsync(_postId);
            if (response.Success && response.Data != null)
            {
                _post = response.Data;
                txtTitle.Text = _post.Title;
                txtContent.Text = _post.Content;
                lblAuthor.Text = $"작성자: {_post.AuthorName}";
                lblDate.Text = $"작성일: {_post.CreatedAt:yyyy-MM-dd HH:mm}";
                lblViews.Text = $"조회수: {_post.ViewCount}";

                // 작성자 본인 또는 관리자(Admin)만 수정/삭제 버튼 활성화
                var currentUser = SessionManager.Instance.CurrentUser;
                bool canManage = SessionManager.Instance.IsAdmin ||
                                 (currentUser != null && currentUser.UserId == _post.AuthorId);

                btnEdit.Enabled = canManage;
                btnDelete.Enabled = canManage;
                if (!canManage)
                {
                    btnEdit.BackColor = Color.FromArgb(203, 213, 225);
                    btnDelete.BackColor = Color.FromArgb(203, 213, 225);
                }
            }
            else
            {
                MessageBox.Show(response.Message ?? "게시글을 불러올 수 없습니다.", "조회 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }

        private async Task OnEditClickAsync()
        {
            if (!SessionManager.Instance.IsLoggedIn)
            {
                MessageBox.Show("게시글 수정은 로그인 이후에만 가능합니다.", "로그인 필요", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_post == null) return;

            using (var editForm = new PostEditForm(EditMode.Edit, _post))
            {
                if (editForm.ShowDialog(this) == DialogResult.OK)
                {
                    DataChanged = true;
                    await LoadPostDetailAsync(); // 수정 후 상세 재조회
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

            if (_post == null) return;

            // 삭제 확인 및 취소 기능
            var confirm = MessageBox.Show(
                $"게시글 No. {_postId} 번을 정말 삭제하시겠습니까?\n삭제 후에는 복구할 수 없습니다.",
                "게시글 삭제 확인 (취소 가능)",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (confirm != DialogResult.Yes)
            {
                return; // 사용자가 [아니요/취소]를 누르면 삭제 중단
            }

            btnDelete.Enabled = false;
            var response = await ApiClient.Instance.DeletePostAsync(_postId);

            if (response.Success)
            {
                MessageBox.Show("게시글이 성공적으로 삭제되었습니다.", "삭제 완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DataChanged = true;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                MessageBox.Show(response.Message ?? "게시글 삭제 중 오류가 발생했습니다.", "삭제 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnDelete.Enabled = true;
            }
        }
    }
}
