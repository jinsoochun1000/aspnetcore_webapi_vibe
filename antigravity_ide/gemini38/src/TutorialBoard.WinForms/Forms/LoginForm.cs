using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using TutorialBoard.WinForms.Services;

namespace TutorialBoard.WinForms.Forms
{
    public class LoginForm : Form
    {
        private TextBox txtUsername = null!;
        private TextBox txtPassword = null!;
        private TextBox txtApiUrl = null!;
        private Button btnLogin = null!;
        private Button btnQuickAdmin = null!;
        private Button btnQuickUser = null!;
        private Label lblStatus = null!;

        public LoginForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "시스템 로그인 - Tutorial CRUD 게시판";
            this.Size = new Size(460, 430);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(245, 247, 250);
            this.Font = new Font("Malgun Gothic", 9.5F, FontStyle.Regular, GraphicsUnit.Point);

            // 헤더 패널
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 85,
                BackColor = Color.FromArgb(30, 41, 59)
            };

            var lblHeaderTitle = new Label
            {
                Text = "ASP.NET Core 10 Web API",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Malgun Gothic", 9F, FontStyle.Regular),
                Location = new Point(24, 16),
                AutoSize = true
            };

            var lblHeaderSub = new Label
            {
                Text = "튜토리얼 게시판 시스템 로그인",
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", 14F, FontStyle.Bold),
                Location = new Point(24, 38),
                AutoSize = true
            };

            headerPanel.Controls.Add(lblHeaderTitle);
            headerPanel.Controls.Add(lblHeaderSub);
            this.Controls.Add(headerPanel);

            // 본문 컨테이너
            int startY = 105;
            int labelX = 35;
            int inputX = 130;
            int inputWidth = 270;

            // 1. 아이디
            var lblUsername = new Label
            {
                Text = "아이디",
                Location = new Point(labelX, startY + 4),
                AutoSize = true,
                Font = new Font("Malgun Gothic", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            txtUsername = new TextBox
            {
                Location = new Point(inputX, startY),
                Width = inputWidth,
                Text = "admin",
                Font = new Font("Malgun Gothic", 10F)
            };

            // 2. 비밀번호
            var lblPassword = new Label
            {
                Text = "비밀번호",
                Location = new Point(labelX, startY + 44),
                AutoSize = true,
                Font = new Font("Malgun Gothic", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            txtPassword = new TextBox
            {
                Location = new Point(inputX, startY + 40),
                Width = inputWidth,
                PasswordChar = '●',
                Font = new Font("Malgun Gothic", 10F)
            };

            // 3. API 서버 URL
            var lblApiUrl = new Label
            {
                Text = "API 서버",
                Location = new Point(labelX, startY + 84),
                AutoSize = true,
                ForeColor = Color.FromArgb(100, 116, 139)
            };
            txtApiUrl = new TextBox
            {
                Location = new Point(inputX, startY + 80),
                Width = inputWidth,
                Text = "http://localhost:5000",
                Font = new Font("Consolas", 9F)
            };

            // 4. 빠른 입력 버튼 그룹
            var lblQuick = new Label
            {
                Text = "테스트 계정:",
                Location = new Point(labelX, startY + 120),
                AutoSize = true,
                ForeColor = Color.FromArgb(100, 116, 139)
            };

            btnQuickAdmin = new Button
            {
                Text = "admin",
                Location = new Point(inputX, startY + 116),
                Width = 130,
                Height = 28,
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Font = new Font("Malgun Gothic", 8.5F)
            };
            btnQuickAdmin.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnQuickAdmin.Click += (s, e) =>
            {
                txtUsername.Text = "admin";
                txtPassword.Clear();
                txtPassword.Focus();
            };

            btnQuickUser = new Button
            {
                Text = "user11",
                Location = new Point(inputX + 138, startY + 116),
                Width = 132,
                Height = 28,
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Font = new Font("Malgun Gothic", 8.5F)
            };
            btnQuickUser.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnQuickUser.Click += (s, e) =>
            {
                txtUsername.Text = "user11";
                txtPassword.Clear();
                txtPassword.Focus();
            };

            // 5. 상태 메시지 레이블
            lblStatus = new Label
            {
                Text = "",
                Location = new Point(labelX, startY + 155),
                Width = 370,
                Height = 24,
                ForeColor = Color.FromArgb(220, 38, 38),
                TextAlign = ContentAlignment.MiddleCenter
            };

            // 6. 로그인 버튼
            btnLogin = new Button
            {
                Text = "로그인",
                Location = new Point(labelX, startY + 185),
                Width = 375,
                Height = 44,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                Font = new Font("Malgun Gothic", 11F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Click += async (s, e) => await PerformLoginAsync();

            this.Controls.Add(lblUsername);
            this.Controls.Add(txtUsername);
            this.Controls.Add(lblPassword);
            this.Controls.Add(txtPassword);
            this.Controls.Add(lblApiUrl);
            this.Controls.Add(txtApiUrl);
            this.Controls.Add(lblQuick);
            this.Controls.Add(btnQuickAdmin);
            this.Controls.Add(btnQuickUser);
            this.Controls.Add(lblStatus);
            this.Controls.Add(btnLogin);

            this.AcceptButton = btnLogin;
            this.ActiveControl = txtPassword;
        }

        private async Task PerformLoginAsync()
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text.Trim();
            string apiUrl = txtApiUrl.Text.Trim();

            if (string.IsNullOrEmpty(username))
            {
                lblStatus.Text = "아이디를 입력해주세요.";
                txtUsername.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                lblStatus.Text = "비밀번호를 입력해주세요.";
                txtPassword.Focus();
                return;
            }

            // UI 비활성화
            SetControlsEnabled(false);
            lblStatus.ForeColor = Color.FromArgb(37, 99, 235);
            lblStatus.Text = "로그인 인증 처리 중입니다...";

            ApiClient.Instance.SetBaseUrl(apiUrl);
            var response = await ApiClient.Instance.LoginAsync(username, password);

            if (response.Success && response.Data != null)
            {
                SessionManager.Instance.SetUser(response.Data);
                lblStatus.ForeColor = Color.FromArgb(22, 163, 74);
                lblStatus.Text = "로그인 성공!";
                await Task.Delay(300);

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                lblStatus.ForeColor = Color.FromArgb(220, 38, 38);
                lblStatus.Text = response.Message ?? "로그인에 실패하였습니다.";
                SetControlsEnabled(true);
                txtPassword.SelectAll();
                txtPassword.Focus();
            }
        }

        private void SetControlsEnabled(bool enabled)
        {
            txtUsername.Enabled = enabled;
            txtPassword.Enabled = enabled;
            txtApiUrl.Enabled = enabled;
            btnLogin.Enabled = enabled;
            btnQuickAdmin.Enabled = enabled;
            btnQuickUser.Enabled = enabled;
        }
    }
}
