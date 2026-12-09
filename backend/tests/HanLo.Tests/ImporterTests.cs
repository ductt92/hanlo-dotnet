using System.Text.Json;
using FluentAssertions;
using HanLo.Api.Data;

namespace HanLo.Tests;

public class ImporterTests
{
    [Fact]
    public void Parses_lesson_json_like_the_react_app()
    {
        const string json = """
        {"id":"3-1","lv":3,"no":1,"title":"Chuyển nhà mới","zh":"我们把沙发搬进来吧","goal":["Nói về chuyển nhà"],
         "words":[["搬","bān","ban","khiêng","帮|我|搬","Bāng wǒ bān","Giúp mình khiêng"],["搬","bān","ban","trùng","","",""],["沙发","shā fā","sa phát","ghế sofa"]],
         "grammar":[{"title":"Câu chữ 把","formula":["Chủ ngữ","把 + Tân ngữ"],"key":1,"ex":[["我把衣服挂好了。","Wǒ bǎ yīfu guà hǎo le.","Tôi treo quần áo rồi."]],"note":"..."}],
         "dialogs":[{"title":"Sắp chuyển nhà","lines":[["梅","你要搬家了？","Nǐ yào bānjiā le?","Bạn sắp chuyển nhà à?"]]}],
         "lecture":{"intro":"Chào","tips":["mẹo"],"outro":"Hết"}}
        """;
        var l = ContentImporter.ParseLesson(JsonDocument.Parse(json).RootElement);

        l.Id.Should().Be("3-1");
        l.Words.Should().HaveCount(2, "chữ trùng trong cùng bài chỉ giữ lần đầu");
        l.Words[0].PinyinPlain.Should().Be("ban");
        l.Words[1].PinyinPlain.Should().Be("shafa");
        l.Words[1].Example.Should().BeEmpty("thiếu phần ví dụ vẫn nạp được");
        l.GrammarPoints[0].KeyIndex.Should().Be(1);
        l.GrammarPoints[0].Examples[0].Vi.Should().Be("Tôi treo quần áo rồi.");
        l.Dialogs[0].Lines[0].Speaker.Should().Be("梅");
        l.Lecture.Tips.Should().ContainSingle();
    }
}
