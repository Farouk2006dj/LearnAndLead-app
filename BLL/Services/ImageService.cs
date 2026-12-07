using LearnAndLeadBackend.BLL.Helpers;

namespace LearnAndLeadBackend.BLL.Services
{
    public interface IImageService 
    {
        public Task<Result<string>> SaveAsync(Stream file, string category);
        public bool Delete(string? relativePath);
    }

    public class ImageService:IImageService
    {
        private const long MaxBytes = 2 * 1024 * 1024; // 2 MB

        private readonly string _root;

        public ImageService(IWebHostEnvironment env)
        {
            _root = Path.Combine(env.WebRootPath, "Uploads");
        }

        public async Task<Result<string>> SaveAsync(Stream file, string category)
        {
            if (file.Length <= 0 || file.Length > MaxBytes)
                return Result<string>.Fail(new Error(ErrorType.Validation, "Image must be between 1 byte and 2 MB."));

            var ext = await DetectExtensionAsync(file);
            if (ext is null)
                return Result<string>.Fail(new Error(ErrorType.Validation, "Unsupported or invalid image. Use JPG, PNG or WebP."));

            var folder = Path.Combine(_root, category);
            Directory.CreateDirectory(folder);

            var fileName = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(folder, fileName);

            await using (var target = File.Create(fullPath))
            {
                await file.CopyToAsync(target);
            }

            return Result<string>.Ok($"{category}/{fileName}");
        }

        public bool Delete(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return true;

            var rootFull = Path.GetFullPath(_root);
            var fileFull = Path.GetFullPath(Path.Combine(_root, relativePath));

            // never delete anything outside the uploads folder
            if (!fileFull.StartsWith(rootFull))
                return false;


            try
            {
                if (File.Exists(fileFull))
                    File.Delete(fileFull);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Cleanup only: never fail the request because of it. The leftover file is harmless.
                // Console.WriteLine($"Could not delete '{relativePath}': {ex.Message}");
                return false;
            };
        }


        //the problem this solves is :
        //Someone uploads photo.png, but it's actually a text file saying Hello.
        //The first bytes are the letters "Hel", which as numbers are 72, 101, 108.
        //None of the stamps match, so the method returns null and SaveAsync rejects the upload. The name .png fooled nobody.
        // Returns ".jpg" / ".png" / ".webp" based on the real file header, or null if none match
        private async Task<string?> DetectExtensionAsync(Stream stream)
        {
            var header = new byte[12];
            var read = await stream.ReadAsync(header, 0, header.Length);

            //When you read from a stream, it's like reading a book with a bookmark: after reading 12 numbers,
            //the bookmark is at number 13. This line puts the bookmark back at the start. If you didn't,
            //the later code that saves the file would begin at number 13,
            //and the saved image would be missing its first 12 numbers and be broken.
            stream.Position = 0; // rewind so the full file gets copied


            //A real image is always bigger than 12 bytes.If the file is shorter, it's not an image, so we stop.
            if (read < 12) return null;

            if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
                return ".jpg";

            if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
                return ".png";

            if (header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
                return ".webp";

            return null;
        }
    }
}
