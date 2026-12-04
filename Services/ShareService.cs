namespace Mediaplayerr.Services;

public static class ShareService
{
    public static async Task ShareFilesAsync(IEnumerable<string> filePaths)
    {
        var paths = filePaths?.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().ToList();
        if (paths == null || paths.Count == 0)
            return;

        await Share.Default.RequestAsync(new ShareMultipleFilesRequest
        {
            Title = "Поделиться",
            Files = paths.Select(p => new ShareFile(p)).ToList()
        });
    }
}