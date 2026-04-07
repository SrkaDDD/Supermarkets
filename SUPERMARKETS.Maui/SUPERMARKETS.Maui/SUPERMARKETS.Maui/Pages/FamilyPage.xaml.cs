using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class FamilyPage : ContentPage
    {
        private readonly ApiService _api;
        private readonly FamilyCartService _family;
        private FamilyInfo? _group;
        private bool _isOwner;

        public FamilyPage(ApiService api, FamilyCartService family)
        {
            InitializeComponent();
            _api = api;
            _family = family;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadAsync();
        }


        private async void OnBackClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//settings");
        }
        private async Task LoadAsync()
        {
            Loader.IsVisible = true;
            NoGroupPanel.IsVisible = false;
            GroupPanel.IsVisible = false;

            try
            {
                await _family.RefreshAsync();
                _group = _family.CurrentGroup;

                if (_group == null)
                {
                    NoGroupPanel.IsVisible = true;
                }
                else
                {
                    ShowGroup(_group);
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
                NoGroupPanel.IsVisible = true;
            }
            finally
            {
                Loader.IsVisible = false;
            }
        }

        private void ShowGroup(FamilyInfo group)
        {
            _isOwner = group.IsOwner;

            GroupNameLabel.Text = group.Name;
            InviteCodeLabel.Text = InviteCodeLabel.Text = string.Join(" ", group.InviteCode.ToCharArray());
            MyRoleLabel.Text = _isOwner ? "Ti si vlasnik grupe" : "Ti si član grupe";
            RefreshCodeBtn.IsVisible = _isOwner;
            DisbandBtn.IsVisible = _isOwner;
            LeaveBtn.IsVisible = !_isOwner;

            // Prikaži "kick" dugme samo za ne-vlasnike, i samo vlasniku
            var membersVm = group.Members.Select(m => new MemberDisplayVm
            {
                UserId = m.UserId,
                DisplayName = m.DisplayName,
                Role = m.IsOwner ? "vlasnik" : "član",
                IsNotOwner = !m.IsOwner && _isOwner  // kick vidljiv samo vlasniku, samo za ostale
            }).ToList();

            MembersCollection.ItemsSource = membersVm;
            GroupPanel.IsVisible = true;
        }

        // ── Kreiranje grupe ──────────────────────────────────────────────────

        private async void OnCreateClicked(object sender, EventArgs e)
        {
            var name = GroupNameEntry.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                await DisplayAlert("Greška", "Unesite ime grupe.", "OK");
                return;
            }

            try
            {
                var nickname = CreateNicknameEntry.Text?.Trim();
                await _api.CreateFamilyAsync(name, nickname);
                await LoadAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
        }

        // ── Pridruživanje grupi ──────────────────────────────────────────────

        private async void OnJoinClicked(object sender, EventArgs e)
        {
            var code = InviteCodeEntry.Text?.Trim().ToUpper();
            if (string.IsNullOrWhiteSpace(code) || code.Length < 6)
            {
                await DisplayAlert("Greška", "Unesite ispravni invite kod.", "OK");
                return;
            }

            try
            {
                var nickname = JoinNicknameEntry.Text?.Trim();
                await _api.JoinFamilyAsync(code, nickname);
                await LoadAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
        }

        // ── Kopiranje koda ───────────────────────────────────────────────────

        private async void OnCopyCodeClicked(object sender, EventArgs e)
        {
            if (_group == null) return;
            await Clipboard.SetTextAsync(_group.InviteCode);
            await DisplayAlert("Kopirano", $"Kod {_group.InviteCode} je kopiran. Pošalji ga članovima familije.", "OK");
        }

        // ── Refresh koda (samo owner) ────────────────────────────────────────

        private async void OnRefreshCodeClicked(object sender, EventArgs e)
        {
            bool ok = await DisplayAlert("Novi kod",
                "Stari kod će prestati da radi. Nastavi?", "Da", "Odustani");
            if (!ok) return;

            try
            {
                var newCode = await _api.RefreshInviteCodeAsync();
                if (newCode != null)
                {
                    InviteCodeLabel.Text = newCode;
                    if (_group != null) _group.InviteCode = newCode;
                    await Clipboard.SetTextAsync(newCode);
                    await DisplayAlert("Novi kod", $"Novi kod je {newCode} i kopiran je u clipboard.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
        }

        // ── Kick člana (samo owner) ──────────────────────────────────────────

        private async void OnKickClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn || btn.CommandParameter is not string userId) return;

            var member = _group?.Members.FirstOrDefault(m => m.UserId == userId);
            bool ok = await DisplayAlert("Izbaci člana",
                $"Izbaci {member?.DisplayName ?? "člana"} iz grupe?", "Da", "Odustani");
            if (!ok) return;

            try
            {
                await _api.KickMemberAsync(userId);
                await LoadAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
        }

        // ── Čuvanje nadimka ──────────────────────────────────────────────────

        private async void OnSaveNicknameClicked(object sender, EventArgs e)
        {
            var nickname = NicknameEntry.Text?.Trim();
            try
            {
                await _api.SetNicknameAsync(nickname);
                NicknameEntry.Text = "";
                await DisplayAlert("Sačuvano", "Nadimak je promijenjen.", "OK");
                await LoadAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
        }

        // ── Napuštanje grupe ─────────────────────────────────────────────────

        private async void OnLeaveClicked(object sender, EventArgs e)
        {
            bool ok = await DisplayAlert("Napusti grupu",
                "Sigurno napuštaš grupu? Tvoje stavke iz zajedničke korpe će biti obrisane.",
                "Da, napusti", "Odustani");
            if (!ok) return;

            try
            {
                await _api.LeaveFamilyAsync();
                await LoadAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
        }

        // ── Gašenje grupe (samo owner) ───────────────────────────────────────

        private async void OnDisbandClicked(object sender, EventArgs e)
        {
            bool ok = await DisplayAlert("Ugasi grupu",
                "Ovo briše cijelu grupu i zajedničku korpu za sve članove. Jesi siguran?",
                "Da, ugasi", "Odustani");
            if (!ok) return;

            try
            {
                await _api.DisbandFamilyAsync();
                await LoadAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
            }
        }

        // ── Prelaz na korpu ──────────────────────────────────────────────────

        private async void OnOpenCartClicked(object sender, EventArgs e)
        {
            ShoppingListPage.OpenFamilyTabOnNext = true;
            await Shell.Current.GoToAsync("//shoppinglist");
        }
    }

    // ViewModel za prikaz članova (dodaje IsNotOwner za binding kick dugmeta)
    public class MemberDisplayVm
    {
        public string UserId { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string Role { get; set; } = "";
        public bool IsNotOwner { get; set; }
    }
}
