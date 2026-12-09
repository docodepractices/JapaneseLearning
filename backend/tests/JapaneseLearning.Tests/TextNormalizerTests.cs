using JapaneseLearning.Api.Common;

namespace JapaneseLearning.Tests;

public class TextNormalizerTests
{
    [Theory]
    [InlineData("HỌC HIỆU", "hoc hieu")]
    [InlineData("trường học", "truong hoc")]
    [InlineData("Đường đi", "duong di")]
    [InlineData("ươ ỳ ẵ ữ", "uo y a u")]
    [InlineData("  gakkou ", "gakkou")]
    [InlineData(null, "")]
    public void Removes_vietnamese_diacritics(string? input, string expected) =>
        Assert.Equal(expected, TextNormalizer.RemoveDiacritics(input));
}
