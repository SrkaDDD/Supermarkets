namespace SUPERMARKETS.Maui.Helpers
{
    // Statička klasa koja prati da li je korisnik u familiji —
    // korisna za binding u XAML-u bez potrebe za ViewModel-om.
    // FamilyCartService poziva Update() u RefreshAsync().
    public static class FamilyState
    {
        public static bool IsInFamily { get; private set; }

        public static void Update(bool isInFamily)
        {
            IsInFamily = isInFamily;
        }
    }
}