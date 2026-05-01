using Firebase.Database;
using Firebase.Database.Query;
using Firebase.Storage;
using FIY.Models;

namespace FIY.Services
{
    public class FirebaseHelper
    {
        private readonly FirebaseClient firebase = new FirebaseClient(
            "https://fiy-mad-project-default-rtdb.asia-southeast1.firebasedatabase.app/");

        private const string StorageBucket = "fiy-mad-project.firebasestorage.app";

        // ─── CACHE ───────────────────────────────────────────────
        // Static so the cache is shared across all FirebaseHelper instances
        private static List<Guide> _cache = null;
        private static DateTime _cacheTime = DateTime.MinValue;
        private const int CacheExpirySeconds = 60;

        public void InvalidateCache()
        {
            _cache = null;
            _cacheTime = DateTime.MinValue;
        }

        // ─── GUIDE CRUD ──────────────────────────────────────────

        public async Task AddGuide(Guide guide)
        {
            await firebase
                .Child("Guides")
                .PostAsync(guide);

            InvalidateCache();
        }

        public async Task<List<Guide>> GetAllGuides()
        {
            // Return cached result if still fresh
            if (_cache != null && (DateTime.Now - _cacheTime).TotalSeconds < CacheExpirySeconds)
                return _cache;

            var result = (await firebase
                .Child("Guides")
                .OnceAsync<Guide>())
                .Select(item => new Guide
                {
                    FirebaseKey = item.Key,
                    OwnerId = item.Object.OwnerId,
                    Author = item.Object.Author,
                    Title = item.Object.Title,
                    Desc = item.Object.Desc,
                    SafetyTools = item.Object.SafetyTools,
                    Steps = item.Object.Steps,
                    StepsList = item.Object.StepsList ?? new List<GuideStep>(),
                    Budget = item.Object.Budget,
                    Category = item.Object.Category,
                    Etc = item.Object.Etc,
                    Views = item.Object.Views
                }).ToList();

            _cache = result;
            _cacheTime = DateTime.Now;
            return result;
        }

        public async Task<List<Guide>> GetGuidesByOwnerId(string ownerId)
        {
            var allGuides = await GetAllGuides();
            return allGuides.Where(g => g.OwnerId == ownerId).ToList();
        }

        public async Task UpdateGuide(Guide guide)
        {
            await firebase
                .Child("Guides")
                .Child(guide.FirebaseKey)
                .PutAsync(guide);

            InvalidateCache();
        }

        public async Task DeleteGuide(string firebaseKey)
        {
            await firebase
                .Child("Guides")
                .Child(firebaseKey)
                .DeleteAsync();

            InvalidateCache();
        }

        // ─── FIREBASE STORAGE ────────────────────────────────────

        public async Task<string> UploadStepImage(string localFilePath, string ownerId)
        {
            var fileName = $"{Guid.NewGuid()}.jpg";

            using var stream = File.OpenRead(localFilePath);

            var downloadUrl = await new FirebaseStorage(StorageBucket)
                .Child("stepImages")
                .Child(ownerId)
                .Child(fileName)
                .PutAsync(stream);

            return downloadUrl;
        }

        public async Task DeleteStepImage(string downloadUrl)
        {
            try
            {
                await new FirebaseStorage(StorageBucket)
                    .Child(GetStoragePathFromUrl(downloadUrl))
                    .DeleteAsync();
            }
            catch
            {
                // Silently ignore — file may already be gone
            }
        }

        private string GetStoragePathFromUrl(string url)
        {
            var uri = new Uri(url);
            var path = uri.AbsolutePath;
            var oIndex = path.IndexOf("/o/") + 3;
            var encodedPath = path.Substring(oIndex);
            return Uri.UnescapeDataString(encodedPath);
        }
    }
}