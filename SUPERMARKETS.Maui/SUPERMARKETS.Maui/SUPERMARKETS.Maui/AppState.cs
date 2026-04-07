using SUPERMARKETS.Maui.Services;
using System.Text.Json;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui
{
    public static class AppState
    {
        public class PendingFridgeData
        {
            public List<ReceiptItemDto> Items { get; set; } = new();
            public string Iic { get; set; } = "";
        }

        public static async Task SavePendingFridge(List<ReceiptItemDto> items, string iic = "")
        {
            try
            {
                var data = new PendingFridgeData { Items = items, Iic = iic };
                var json = JsonSerializer.Serialize(data);
                var path = Path.Combine(FileSystem.AppDataDirectory, "pending_fridge.json");
                await File.WriteAllTextAsync(path, json);
                System.Diagnostics.Debug.WriteLine($"FRIDGE_DEBUG: Saved {items.Count} items");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"FRIDGE_DEBUG Save FAILED: {ex.Message}");
            }
        }

        public static PendingFridgeData? LoadPendingFridge()
        {
            try
            {
                var path = Path.Combine(FileSystem.AppDataDirectory, "pending_fridge.json");
                if (!File.Exists(path)) return null;
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<PendingFridgeData>(json);
            }
            catch { return null; }
        }

        public static bool HasPendingFridge
        {
            get
            {
                var path = Path.Combine(FileSystem.AppDataDirectory, "pending_fridge.json");
                return File.Exists(path);
            }
        }

        public static void ClearPendingFridge()
        {
            var path = Path.Combine(FileSystem.AppDataDirectory, "pending_fridge.json");
            if (File.Exists(path)) File.Delete(path);
        }

        // Punoljetnost — postavlja se pri prijavi ili promjeni profila
        public static bool IsAdult { get; set; } = false;

        public static void SetAgeFromProfile(string? dateOfBirth)
        {
            if (DateOnly.TryParse(dateOfBirth, out var dob))
                IsAdult = dob.AddYears(18) <= DateOnly.FromDateTime(DateTime.Today);
            else
                IsAdult = false;
        }
    }
}