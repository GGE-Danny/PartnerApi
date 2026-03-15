// TODO: GemBox.Document v30 removed PdfSaveOptions from the free tier.
// Update the GemBox license or switch to a supported PDF library before enabling this service.

namespace MerchantPortal.API.Services;

public class PdfService
{
    public static void GenerateProtectedPdf(string content, string outputFilePath, string password)
    {
        throw new NotSupportedException("PDF generation requires a compatible GemBox.Document license. See PdfService.cs for details.");
    }

    public static void DeleteFile(string filePath)
    {
        try
        {
            string protectedFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, filePath);
            if (File.Exists(protectedFilePath))
                File.Delete(protectedFilePath);
            else
                Console.WriteLine($"File not found: {protectedFilePath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error deleting file: {ex.Message}");
        }
    }
}
