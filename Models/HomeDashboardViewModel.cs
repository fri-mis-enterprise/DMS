namespace Document_Management.Models;

public sealed class HomeDashboardViewModel
{
    public string Username { get; init; } = string.Empty;

    public long ActiveDocuments { get; init; }

    public long UploadedThisMonth { get; init; }

    public long TotalPages { get; init; }

    public long StorageUsedBytes { get; init; }

    public string FormattedStorageUsed => FormatFileSize(StorageUsedBytes);

    public long MyUploadsThisMonth { get; init; }

    public long MyUploadsTotal { get; init; }

    public long MyOcrFailed { get; init; }

    public long MyOcrInProgress { get; init; }

    public long MyMissingBoxNumber { get; init; }

    public bool MyDocumentsNeedAttention => MyOcrFailed + MyOcrInProgress + MyMissingBoxNumber > 0;

    public List<RecentDocument> RecentDocuments { get; init; } = [];

    public List<CountItem> MonthlyUploads { get; init; } = [];

    public long MonthlyUploadsMax => MonthlyUploads.Count == 0 ? 0 : MonthlyUploads.Max(item => item.Count);

    public List<CountItem> TopCategories { get; init; } = [];

    public AdminStatistics? Admin { get; init; }

    public static string FormatFileSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var size = Math.Max(0, bytes);
        var unitIndex = 0;
        var displaySize = (double)size;

        while (displaySize >= 1024 && unitIndex < units.Length - 1)
        {
            displaySize /= 1024;
            unitIndex++;
        }

        return unitIndex == 0
            ? $"{displaySize:0} {units[unitIndex]}"
            : $"{displaySize:0.##} {units[unitIndex]}";
    }

    public sealed record CountItem(string Label, long Count);

    public sealed record StorageItem(string Label, long Count, long Bytes);

    public sealed record RecentDocument(int Id, string Name, string OriginalFilename, string Category, DateTime DateUploaded);

    public sealed class AdminStatistics
    {
        public long OcrPending { get; init; }

        public long OcrProcessing { get; init; }

        public long OcrFailed { get; init; }

        public DateTime? OldestOcrQueuedAt { get; init; }

        public double? AverageOcrSeconds { get; init; }

        public long TrashCount { get; init; }

        public long TrashBytes { get; init; }

        public long ActiveAccounts { get; init; }

        public long DownloadsLast30Days { get; init; }

        public List<StorageItem> ByCompany { get; init; } = [];

        public List<StorageItem> ByDepartment { get; init; } = [];

        public List<CountItem> TopUploadersThisMonth { get; init; } = [];
    }
}
