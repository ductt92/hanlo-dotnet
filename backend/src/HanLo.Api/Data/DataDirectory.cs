namespace HanLo.Api.Data;

public static class DataDirectory
{
    // Nội dung bài học dùng chung với app React: frontend/app/src/data/lessons*.json
    private static readonly string[] Candidates = [Path.Combine("frontend", "app", "src", "data"), "data"];

    /// <summary>Thư mục chứa lessons*.json: cấu hình Content:DataDir, nếu không có thì dò ngược lên tìm.</summary>
    public static string Resolve(string? configured, string contentRoot)
    {
        if (!string.IsNullOrWhiteSpace(configured)) return Path.GetFullPath(configured, contentRoot);
        for (var dir = new DirectoryInfo(contentRoot); dir is not null; dir = dir.Parent)
            foreach (var rel in Candidates)
            {
                var candidate = Path.Combine(dir.FullName, rel);
                if (File.Exists(Path.Combine(candidate, "lessons.json"))) return candidate;
            }
        throw new DirectoryNotFoundException("Không tìm thấy thư mục chứa lessons.json. Đặt Content:DataDir.");
    }
}
