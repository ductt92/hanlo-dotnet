namespace HanLo.Core.Entities;

/// <summary>
/// Một khóa localStorage của app React (vd. "hanlo-v2": thẻ ôn tập, tiến độ bài, chuỗi ngày) lưu nguyên dạng JSON.
/// Version tăng mỗi lần ghi, dùng cho khóa lạc quan: ghi đè chỉ khi client đang giữ đúng bản mới nhất.
/// </summary>
public class SyncDoc
{
    public string Key { get; set; } = "";
    public string Data { get; set; } = "null";
    public long Version { get; set; }
    public DateTime UpdatedAt { get; set; }
}
