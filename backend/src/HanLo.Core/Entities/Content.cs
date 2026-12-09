namespace HanLo.Core.Entities;

/// <summary>Cấp độ HSK 3.0 (0 = Nhập môn, 7 = Cấp 7–9 gộp).</summary>
public class Level
{
    public int Number { get; set; }
    public string Hanzi { get; set; } = "";
    public string Name { get; set; } = "";
    public string Summary { get; set; } = "";
    public int? Words { get; set; }
    public int? Grammar { get; set; }
    public int? Characters { get; set; }
    public string? Source { get; set; }
    public string Stage { get; set; } = "";
    public List<Lesson> Lessons { get; set; } = [];
}

/// <summary>Một bài học. Id dạng "cấp-số bài", ví dụ "3-1", giữ như bản React để link cũ vẫn đúng.</summary>
public class Lesson
{
    public string Id { get; set; } = "";
    public int LevelNumber { get; set; }
    public int No { get; set; }
    public string Title { get; set; } = "";
    public string Zh { get; set; } = "";
    public List<string> Goals { get; set; } = [];
    public Lecture Lecture { get; set; } = new();
    public List<Word> Words { get; set; } = [];
    public List<GrammarPoint> GrammarPoints { get; set; } = [];
    public List<Dialog> Dialogs { get; set; } = [];
}

public class Lecture
{
    public string Intro { get; set; } = "";
    public List<string> Tips { get; set; } = [];
    public string Outro { get; set; } = "";
}

public class Word
{
    public int Id { get; set; }
    public string LessonId { get; set; } = "";
    public int LevelNumber { get; set; }
    public int Order { get; set; }
    public string Hanzi { get; set; } = "";
    public string Pinyin { get; set; } = "";
    /// <summary>Pinyin bỏ dấu, viết liền, để tra "nihao" ra 你好.</summary>
    public string PinyinPlain { get; set; } = "";
    public string HanViet { get; set; } = "";
    public string Meaning { get; set; } = "";
    /// <summary>Câu ví dụ, các từ tách bằng "|".</summary>
    public string Example { get; set; } = "";
    public string ExamplePinyin { get; set; } = "";
    public string ExampleMeaning { get; set; } = "";
    public Lesson? Lesson { get; set; }
}

public class GrammarPoint
{
    public int Id { get; set; }
    public string LessonId { get; set; } = "";
    public int Order { get; set; }
    public string Title { get; set; } = "";
    public List<string> Formula { get; set; } = [];
    /// <summary>Vị trí phần then chốt trong công thức (để tô màu).</summary>
    public int? KeyIndex { get; set; }
    public string Note { get; set; } = "";
    public List<Sentence> Examples { get; set; } = [];
}

public class Dialog
{
    public int Id { get; set; }
    public string LessonId { get; set; } = "";
    public int Order { get; set; }
    public string Title { get; set; } = "";
    public List<DialogLine> Lines { get; set; } = [];
}

public class Sentence
{
    public string Zh { get; set; } = "";
    public string Py { get; set; } = "";
    public string Vi { get; set; } = "";
}

public class DialogLine
{
    public string Speaker { get; set; } = "";
    public string Zh { get; set; } = "";
    public string Py { get; set; } = "";
    public string Vi { get; set; } = "";
}
