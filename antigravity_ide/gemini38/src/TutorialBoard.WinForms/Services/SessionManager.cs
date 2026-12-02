using System;
using TutorialBoard.Shared.DTOs;

namespace TutorialBoard.WinForms.Services
{
    public class SessionManager
    {
        private static SessionManager? _instance;
        public static SessionManager Instance => _instance ??= new SessionManager();

        public LoginResponse? CurrentUser { get; private set; }
        public bool IsLoggedIn => CurrentUser != null && !string.IsNullOrEmpty(CurrentUser.Token);
        public bool IsAdmin => CurrentUser != null && string.Equals(CurrentUser.Role, "ADMIN", StringComparison.OrdinalIgnoreCase);

        private SessionManager() { }

        public void SetUser(LoginResponse user)
        {
            CurrentUser = user;
            ApiClient.Instance.SetAuthToken(user.Token);
        }

        public void Logout()
        {
            CurrentUser = null;
            ApiClient.Instance.SetAuthToken(null);
        }
    }
}
