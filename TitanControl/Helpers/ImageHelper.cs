using Avalonia.Media.Imaging;
using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace TitanControl.Helpers
{
    public class ImageHelper
    {
        private static readonly HttpClient _httpClient = new();

        public static async Task<Bitmap?> LoadImageAsync(string path)
        {
            return await Task.Run(async () =>
            {
                byte[] bytes;
                if (IsNetworkImage(path)) 
                    bytes = await _httpClient.GetByteArrayAsync(path);
                else 
                    bytes = await File.ReadAllBytesAsync(path);
                using var stream = new MemoryStream(bytes);

                return new Bitmap(stream);
            });
        }

        public static bool IsNetworkImage(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            return Uri.TryCreate(path, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp ||
                    uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
