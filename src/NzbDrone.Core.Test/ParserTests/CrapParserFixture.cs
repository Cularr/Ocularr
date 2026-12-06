using System;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class CrapParserFixture : CoreTest
    {
        [TestCase("76El6LcgLzqb426WoVFg1vVVVGx4uCYopQkfjmLe")]
        [TestCase("Vrq6e1Aba3U amCjuEgV5R2QvdsLEGYF3YQAQkw8")]
        [TestCase("TDAsqTea7k4o6iofVx3MQGuDK116FSjPobMuh8oB")]
        [TestCase("yp4nFodAAzoeoRc467HRh1mzuT17qeekmuJ3zFnL")]
        [TestCase("oxXo8S2272KE1 lfppvxo3iwEJBrBmhlQVK1gqGc")]
        [TestCase("dPBAtu681Ycy3A4NpJDH6kNVQooLxqtnsW1Umfiv")]
        [TestCase("password - \"bdc435cb-93c4-4902-97ea-ca00568c3887.337\" yEnc")]
        [TestCase("185d86a343e39f3341e35c4dad3f9959")]
        [TestCase("ba27283b17c00d01193eacc02a8ba98eeb523a76")]
        [TestCase("45a55debe3856da318cc35882ad07e43cd32fd15")]
        [TestCase("86420f8ee425340d8894bf3bc636b66404b95f18")]
        [TestCase("ce39afb7da6cf7c04eba3090f0a309f609883862")]
        [TestCase("THIS SHOULD NEVER PARSE")]
        [TestCase("Vh1FvU3bJXw6zs8EEUX4bMo5vbbMdHghxHirc.cbz")]
        [TestCase("0e895c37245186812cb08aab1529cf8ee389dd05.cbz")]
        [TestCase("08bbc153931ce3ca5fcafe1b92d3297285feb061.cbz")]
        [TestCase("185d86a343e39f3341e35c4dad3ff159")]
        [TestCase("ah63jka93jf0jh26ahjas961.cbz")]
        [TestCase("qrdSD3rYzWb7cPdVIGSn4E7")]
        [TestCase("QZC4HDl7ncmzyUj9amucWe1ddKU1oFMZDd8r0dEDUsTd")]
        [TestCase("abc.xyz.af6021c37f7852")]
        [TestCase("e096aeb3c2c0483a96f5b32fc6d10ff5")]
        [TestCase("_unpack e096aeb3c2c0483a96f5b32fc6d10ff5.cbz")]
        public void should_not_parse_crap(string title)
        {
            Parser.Parser.ParseTitle(title).Should().BeNull();
            ExceptionVerification.IgnoreWarns();
        }

        [TestCase("علم نف) أ.دعادل الأبيض ٢٠٢٤ ٣ ٣")]
        [TestCase("ror-240618_1007-1022-")]
        public void should_parse_unknown_formats_without_error(string title)
        {
            Parser.Parser.ParseTitle(title).Should().NotBeNull();
        }

        [Test]
        public void should_not_parse_md5()
        {
            var hash = "CRAPPY TEST SEED";

            var hashAlgo = System.Security.Cryptography.MD5.Create();

            var repetitions = 100;
            var success = 0;
            for (var i = 0; i < repetitions; i++)
            {
                var hashData = hashAlgo.ComputeHash(System.Text.Encoding.Default.GetBytes(hash));

                hash = BitConverter.ToString(hashData).Replace("-", "");

                if (Parser.Parser.ParseTitle(hash) == null)
                {
                    success++;
                }
            }

            success.Should().Be(repetitions);
        }

        [TestCase(32)]
        [TestCase(40)]
        public void should_not_parse_random(int length)
        {
            var charset = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

            var hashAlgo = new Random();

            var repetitions = 500;
            var success = 0;
            for (var i = 0; i < repetitions; i++)
            {
                var hash = new StringBuilder(length);

                for (var x = 0; x < length; x++)
                {
                    hash.Append(charset[hashAlgo.Next() % charset.Length]);
                }

                if (Parser.Parser.ParseTitle(hash.ToString()) == null)
                {
                    success++;
                }
            }

            success.Should().Be(repetitions);
        }

        [TestCase("theseriestitle1618finale")]
        public void should_not_parse_file_name_without_proper_spacing(string fileName)
        {
            Parser.Parser.ParseTitle(fileName).Should().BeNull();
        }

        [TestCase("Series Title (2018) Complete 360p Digital-NEXT")]
        [TestCase("Series Title Ch. 0001-1001 [Group]")]
        [TestCase("Series Title Ch. 10-2018 [Group]")]
        [TestCase("Series Title - c001-097.5 [Group]")]
        [TestCase("Series Title Ch.1100 - 2023 (Digital)")]
        [TestCase("Series Title Ch. 1100 - 1000 [Group]")]
        [TestCase("Series Title Cap. 1100 - 1000 [Group]")]
        [TestCase("Series Title v01 c012.6-013 [Group]")]
        [TestCase("Series Title c097.5-098 [Group]")]
        [TestCase("Series Title Vol.10.5.cbz")]
        [TestCase("Series Title v10.5 [Group]")]
        [TestCase("Series Title 100 SP01")]
        [TestCase("Foo 50 SP01.cbz")]
        [TestCase("Record 014 (between chapter 083 and ch084) SP11")]
        [TestCase("Series Title v1 Annual 01 (1967)")]
        [TestCase("Series Title Vol. 1 Annual 01")]
        [TestCase("Volume 12 - Volume Title!.cbz")]
        [TestCase("Chapter 12 - The Promise")]
        [TestCase("시리즈 제목 1.5권")]
        [TestCase("작품 2.5 권")]
        [TestCase("作品 2.5 巻")]
        [TestCase("작품 제 2.5 권")]
        [TestCase("제12권")]
        [TestCase("제14권 시리즈 제목")]
        [TestCase("제1화–제551화 (완결)")]
        [TestCase("[완결] 제12권")]
        [TestCase("[완결] 제1화–제10화")]
        [TestCase("제 12권")]
        [TestCase("[완결] 제 12권")]
        [TestCase("제 1화–제 551화 (완결)")]
        [TestCase("제1권-제3권")]
        [TestCase("第1巻～第3巻")]
        [TestCase("1권-5권")]
        [TestCase("시리즈 제목 제10.5화-제11화")]
        [TestCase("시리즈 제목 제1화-제10.5화")]
        [TestCase("シリーズタイトル 第10.5話-11話")]
        [TestCase("Series Title-01.cbz")]
        [TestCase("Series Title-123.cbz")]
        [TestCase("Series-Title-51.cbz")]
        [TestCase("Series-Title-10.cbz")]
        [TestCase("Series Title v001,003,005 (Digital)")]
        [TestCase("Series Title v001,002,004")]
        [TestCase("Series Title v098,100 (Digital)")]
        [TestCase("Series Title v01, 123")]
        [TestCase("Series Title v01,100")]
        [TestCase("シリーズタイトル 第10.5話-第11話")]
        [TestCase("시리즈 제목 제10.5화-11화")]
        [TestCase("[Group] 시리즈 제목 1.25卷")]
        [TestCase("Series Title (v1 Annual 01).cbz")]
        [TestCase("Series Title 100 SP01v2.cbz")]
        [TestCase("Series Title 100 {SP01}.cbz")]
        [TestCase("Series Title - c001-006x1 (v01) [Renzokusei Scans]")]
        [TestCase("Название серии Глава 2-2")]
        [TestCase("5.1화")]
        [TestCase("Series Title v01c001-006x1.cbz")]
        public void should_not_parse_invalid_release_name(string fileName)
        {
            Parser.Parser.ParseTitle(fileName).Should().BeNull();
        }

        [TestCase("Specials/Series - Chapter Title (part 1)")]
        public void should_not_parse_special_with_part_number(string fileName)
        {
            Parser.Parser.ParseTitle(fileName).Should().BeNull();
        }
    }
}
