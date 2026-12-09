namespace HanLo.Api.Data;

public static class DataDirectory
{
    /// <summary>Thư mục chứa lessons*.json: cấu hình Content:DataDir, nếu không có thì dò ngược lên tìm thư mục "data".</summary>
    public static string Resolve(string? configured, string contentRoot)
    {
        if (!string.IsNullOrWhiteSpace(configured)) return Path.GetFullPath(configured, contentRoot);
        for (var dir = new DirectoryInfo(contentRoot); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "data");
            if (File.Exists(Path.Combine(candidate, "lessons.json"))) return candidate;
        }
        throw new DirectoryNotFoundException("Không tìm thấy thư mục data chứa lessons.json. Đặt Content:DataDir.");
    }
}
