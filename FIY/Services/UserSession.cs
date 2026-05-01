namespace FIY.Services
{
    public static class UserSession
    {
        private const string OwnerIdKey = "owner_id";

        public static string GetOwnerId()
        {
            string ownerId = Preferences.Get(OwnerIdKey, string.Empty);

            if (string.IsNullOrEmpty(ownerId))
            {
                ownerId = Guid.NewGuid().ToString();
                Preferences.Set(OwnerIdKey, ownerId);
            }

            return ownerId;
        }
    }
}