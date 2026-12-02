using System;
using System.Windows.Forms;
using TutorialBoard.WinForms.Forms;

namespace TutorialBoard.WinForms
{
    internal static class Program
    {
        /// <summary>
        /// 해당 애플리케이션의 주 진입점입니다.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // 1. 프로그램 시작 시 로그인 창 표시
            using (var loginForm = new LoginForm())
            {
                var result = loginForm.ShowDialog();
                if (result == DialogResult.OK)
                {
                    // 2. 로그인 성공 시 메인 게시판 창 실행
                    Application.Run(new MainBoardForm());
                }
                else
                {
                    // 로그인 창 닫기/취소 시 프로그램 종료
                    Application.Exit();
                }
            }
        }
    }
}