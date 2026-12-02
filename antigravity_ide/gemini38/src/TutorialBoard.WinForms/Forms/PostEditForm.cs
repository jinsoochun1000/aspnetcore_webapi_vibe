using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using TutorialBoard.Shared.DTOs;
using TutorialBoard.WinForms.Services;

namespace TutorialBoard.WinForms.Forms
{
    public enum EditMode
    {
        Create,
        Edit
    }

    public class PostEditForm : Form
    {
        private readonly EditMode _mode;
        private readonly long _postId;
        private readonly PostDetailDto? _initialPost;

        private TextBox txtTitle = null!;
        private TextBox txtContent = null!;
        private Label lblAuthor = null!;
        private Button btnSave = null!;
        private Button btnCancel = null!;
        private Label lblMessage = null!;

        public PostEditForm(EditMode mode, PostDetailDto? initialPost = null)
        {
            _mode = mode;
            _initialPost = initialPost;
            _postId = initialPost?.PostId ?? 0;

            InitializeComponent();
            PopulateData();
        }

        private void InitializeComponent()
        {
            bool isEdit = _mode == EditMode.Edit;
            this.Text = isEdit ? $"게시글 수정 - No. {_postId}" : "신규 게시글 등록";
            this.Size = new Size(680, 560);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(248, 250, 252);
            this.Font = new Font("Malgun Gothic", 9.5F, FontStyle.Regular, GraphicsUnit.Point);

            // 헤더 패널
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = isEdit ? Color.FromArgb(15, 118, 110) : Color.FromArgb(30, 64, 175)
            };

            var lblHeader = new Label
            {
                Text = isEdit ? "✏️ 게시글 수정하기" : "📝 새 게시글 작성",
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", 13F, FontStyle.Bold),
                Location = new Point(20, 16),
                AutoSize = true
            };
            headerPanel.Controls.Add(lblHeader);
            this.Controls.Add(headerPanel);

            int startY = 75;
            int marginX = 25;
            int fullWidth = 615;

            // 작성자 정보 표시
            var user = SessionManager.Instance.CurrentUser;
            lblAuthor = new Label
            {
                Text = $"작성자: {user?.FullName ?? "사용자"} ({user?.Username ?? ""})",
                Location = new Point(marginX, startY),
                AutoSize = true,
                ForeColor = Color.FromArgb(71, 85, 105),
                Font = new Font("Malgun Gothic", 9F, FontStyle.Bold)
            };
            this.Controls.Add(lblAuthor);

            // 제목 라벨 & 입력창
            var lblTitle = new Label
            {
                Text = "제목",
                Location = new Point(marginX, startY + 25),
                AutoSize = true,
                Font = new Font("Malgun Gothic", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59)
            };
            txtTitle = new TextBox
            {
                Location = new Point(marginX, startY + 48),
                Width = fullWidth,
                Font = new Font("Malgun Gothic", 10F)
            };
            this.Controls.Add(lblTitle);
            this.Controls.Add(txtTitle);

            // 본문 내용 라벨 & 멀티라인 텍스트박스
            var lblContent = new Label
            {
                Text = "내용",
                Location = new Point(marginX, startY + 85),
                AutoSize = true,
                Font = new Font("Malgun Gothic", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59)
            };
            txtContent = new TextBox
            {
                Location = new Point(marginX, startY + 108),
                Width = fullWidth,
                Height = 250,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Malgun Gothic", 10F)
            };
            this.Controls.Add(lblContent);
            this.Controls.Add(txtContent);

            // 메시지 표시 라벨
            lblMessage = new Label
            {
                Text = "",
                Location = new Point(marginX, startY + 368),
                Width = 350,
                Height = 25,
                ForeColor = Color.FromArgb(220, 38, 38),
                TextAlign = ContentAlignment.MiddleLeft
            };
            this.Controls.Add(lblMessage);

            // 하단 버튼 영역
            btnSave = new Button
            {
                Text = isEdit ? "💾 수정완료" : "💾 등록하기",
                Location = new Point(390, startY + 365),
                Width = 120,
                Height = 38,
                BackColor = isEdit ? Color.FromArgb(13, 148, 136) : Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", 10F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += async (s, e) => await SavePostAsync();

            btnCancel = new Button
            {
                Text = "취소",
                Location = new Point(520, startY + 365),
                Width = 120,
                Height = 38,
                BackColor = Color.FromArgb(226, 232, 240),
                ForeColor = Color.FromArgb(51, 65, 85),
                Font = new Font("Malgun Gothic", 10F),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Click += (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(txtTitle.Text) || !string.IsNullOrWhiteSpace(txtContent.Text))
                {
                    var confirm = MessageBox.Show(
                        "작성 중인 내용이 저장되지 않습니다.\n정말 취소하시겠습니까?",
                        "취소 확인",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (confirm != DialogResult.Yes)
                    {
                        return;
                    }
                }
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };

            this.Controls.Add(btnSave);
            this.Controls.Add(btnCancel);
            this.CancelButton = btnCancel;
        }

        private void PopulateData()
        {
            if (_mode == EditMode.Edit && _initialPost != null)
            {
                txtTitle.Text = _initialPost.Title;
                txtContent.Text = _initialPost.Content;
            }
        }

        private async Task SavePostAsync()
        {
            string title = txtTitle.Text.Trim();
            string content = txtContent.Text.Trim();

            if (string.IsNullOrEmpty(title))
            {
                lblMessage.Text = "게시글 제목을 입력해주세요.";
                txtTitle.Focus();
                return;
            }

            if (string.IsNullOrEmpty(content))
            {
                lblMessage.Text = "게시글 내용을 입력해주세요.";
                txtContent.Focus();
                return;
            }

            btnSave.Enabled = false;
            btnCancel.Enabled = false;
            lblMessage.ForeColor = Color.FromArgb(37, 99, 235);
            lblMessage.Text = "저장 처리 중입니다...";

            if (_mode == EditMode.Create)
            {
                var request = new CreatePostRequest
                {
                    Title = title,
                    Content = content
                };

                var response = await ApiClient.Instance.CreatePostAsync(request);
                if (response.Success)
                {
                    MessageBox.Show("게시글이 성공적으로 등록되었습니다.", "등록 완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    lblMessage.ForeColor = Color.FromArgb(220, 38, 38);
                    lblMessage.Text = response.Message ?? "등록 중 오류가 발생했습니다.";
                    btnSave.Enabled = true;
                    btnCancel.Enabled = true;
                }
            }
            else // Edit
            {
                var request = new UpdatePostRequest
                {
                    Title = title,
                    Content = content
                };

                var response = await ApiClient.Instance.UpdatePostAsync(_postId, request);
                if (response.Success)
                {
                    MessageBox.Show("게시글이 성공적으로 수정되었습니다.", "수정 완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    lblMessage.ForeColor = Color.FromArgb(220, 38, 38);
                    lblMessage.Text = response.Message ?? "수정 중 오류가 발생했습니다.";
                    btnSave.Enabled = true;
                    btnCancel.Enabled = true;
                }
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!SessionManager.Instance.IsLoggedIn)
            {
                MessageBox.Show("게시글 수정/작성은 로그인 이후에만 진입 가능합니다.", "로그인 필요", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            }
        }
    }
}
