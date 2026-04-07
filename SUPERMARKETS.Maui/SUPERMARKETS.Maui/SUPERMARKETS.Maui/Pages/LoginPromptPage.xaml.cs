namespace SUPERMARKETS.Maui.Pages
{
    public partial class LoginPromptPage : ContentPage
    {
        public event Action<string>? ResultSelected;

        public LoginPromptPage()
        {
            InitializeComponent();
        }

        private void OnLoginClicked(object sender, EventArgs e)
        {
            ResultSelected?.Invoke("login");
        }

        private void OnRegisterClicked(object sender, EventArgs e)
        {
            ResultSelected?.Invoke("register");
        }

        private void OnBackdropTapped(object sender, EventArgs e)
        {
            ResultSelected?.Invoke("cancel");
        }
    }
}