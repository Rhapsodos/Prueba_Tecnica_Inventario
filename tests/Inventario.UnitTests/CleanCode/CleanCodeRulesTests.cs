using System.Text.RegularExpressions;
namespace Inventario.UnitTests.CleanCode
{
    public sealed partial class CleanCodeRulesTests
    {
        private static readonly IReadOnlyList<SourceCodeFile> ProductionCode = SourceCodeFile.LoadProductionCode();
        [Fact]
        public void ProductionCodeExists() => Assert.NotEmpty(ProductionCode);
        [Fact]
        public void BlankLinesAppearOnlyRightBeforeReturn()
        {
            var violations = ProductionCode.SelectMany(BlankLineViolations).ToList();

            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }
        [Fact]
        public void EachFileDeclaresOneTypeAtMost()
        {
            var violations = ProductionCode.Where(file => file.Lines.Count(TypeDeclaration().IsMatch) > 1).ToList();

            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }
        [Fact]
        public void ThereIsNoCommentedOutCode()
        {
            var violations = ProductionCode.SelectMany(file => Matching(file, CommentedOutCode())).ToList();

            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }
        [Fact]
        public void CommentsAreWrittenInEnglish()
        {
            var violations = ProductionCode.SelectMany(file => Matching(file, SpanishComment())).ToList();

            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }
        private static IEnumerable<string> BlankLineViolations(SourceCodeFile file)
        {
            for (var index = 1; index < file.Lines.Count - 1; index++)
            {
                if (!IsAllowedLine(file.Lines, index))
                {
                    yield return $"{file.RelativePath}:{index + 1}";
                }
            }
        }
        private static bool IsAllowedLine(IReadOnlyList<string> lines, int index)
        {
            var current = lines[index].Trim();
            var previous = lines[index - 1].Trim();
            var next = lines[index + 1].Trim();
            var blankBeforeReturn = IsReturnStatement(next) && previous is not ("" or "{");
            var returnAfterStatement = previous is not ("" or "{") && !previous.EndsWith(':');

            return current.Length == 0 ? blankBeforeReturn : !IsReturnStatement(current) || !returnAfterStatement;
        }
        private static bool IsReturnStatement(string line) =>
            line == "return;" || line.StartsWith("return ", StringComparison.Ordinal);
        private static IEnumerable<string> Matching(SourceCodeFile file, Regex pattern) =>
            file.Lines
                .Select((line, index) => (line, index))
                .Where(entry => pattern.IsMatch(entry.line))
                .Select(entry => $"{file.RelativePath}:{entry.index + 1}: {entry.line.Trim()}");
        [GeneratedRegex(@"^\s*(public|internal|private|protected|file)?\s*((sealed|static|abstract|partial|readonly)\s+)*(class|record|enum|interface|struct)\s+\w+")]
        private static partial Regex TypeDeclaration();
        [GeneratedRegex(@"^\s*//(?!/).*([;{}]|=>)\s*$")]
        private static partial Regex CommentedOutCode();
        [GeneratedRegex(@"//.*[áéíóúñÁÉÍÓÚÑ¿¡]")]
        private static partial Regex SpanishComment();
    }
}
