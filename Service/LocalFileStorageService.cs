namespace Document_Management.Service
{
    public sealed class LocalFileStorageService : ICloudStorageService
    {
        private readonly string _storageRoot;

        public LocalFileStorageService(IWebHostEnvironment environment)
        {
            var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
            _storageRoot = Path.Combine(webRoot, "files");
        }

        public async Task<string> UploadFileAsync(IFormFile file, string objectName, CancellationToken cancellationToken = default)
        {
            if (file is null || file.Length == 0)
            {
                throw new ArgumentException("File is empty or null", nameof(file));
            }

            var filePath = GetFilePath(objectName);
            cancellationToken.ThrowIfCancellationRequested();
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            var temporaryPath = filePath + $".{Guid.NewGuid():N}.tmp";

            try
            {
                await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                {
                    await file.CopyToAsync(stream, cancellationToken);
                }

                cancellationToken.ThrowIfCancellationRequested();
                File.Move(temporaryPath, filePath, overwrite: true);
                return objectName;
            }
            finally
            {
                File.Delete(temporaryPath);
            }
        }

        public Task<Stream> DownloadFileStreamAsync(string objectName, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Stream stream = new FileStream(GetFilePath(objectName), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 81920, useAsync: true);
            return Task.FromResult(stream);
        }

        public Task<bool> DeleteFileAsync(string objectName, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var filePath = GetFilePath(objectName);
            if (!File.Exists(filePath))
            {
                return Task.FromResult(false);
            }

            File.Delete(filePath);
            return Task.FromResult(true);
        }

        public Task<string> GetSignedUrlAsync(string objectName, TimeSpan expiry, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("Local documents must be downloaded through the application's access-checked download actions.");
        }

        private string GetFilePath(string objectName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(objectName);
            var parts = objectName.Split('/');
            if (parts.Length < 2 || !string.Equals(parts[0], "Files", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Document paths must begin with Files/.", nameof(objectName));
            }

            foreach (var part in parts.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(part) || part is "." or ".." ||
                    part.EndsWith('.') || part.EndsWith(' ') ||
                    part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                    part.IndexOfAny(['<', '>', ':', '"', '\\', '|', '?', '*']) >= 0 ||
                    part.Any(char.IsControl))
                {
                    throw new ArgumentException("Document path contains an invalid folder or file name.", nameof(objectName));
                }
            }

            return Path.Combine(_storageRoot, Path.Combine(parts[1..]));
        }
    }
}
