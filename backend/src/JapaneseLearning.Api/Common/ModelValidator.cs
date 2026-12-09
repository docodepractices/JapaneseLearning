using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace JapaneseLearning.Api.Common;

/// <summary>
/// Kiểm tra DataAnnotations cho cả object lồng nhau (danh sách câu hỏi, đáp án, từ vựng...).
/// Dùng khi đọc JSON từ file — không đi qua model validation của MVC.
/// </summary>
public static class ModelValidator
{
    public static List<string> Validate(object root)
    {
        var errors = new List<string>();
        Walk(root, "", errors);
        return errors;
    }

    private static void Walk(object obj, string path, List<string> errors)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(obj, new ValidationContext(obj), results, validateAllProperties: true);
        errors.AddRange(results.Select(r => $"{path}{string.Join(",", r.MemberNames)}: {r.ErrorMessage}"));

        foreach (var prop in obj.GetType().GetProperties())
        {
            if (prop.PropertyType == typeof(string) || prop.GetIndexParameters().Length > 0) continue;
            if (prop.GetValue(obj) is not IEnumerable items) continue;
            var i = 0;
            foreach (var item in items)
            {
                if (item is not null && item is not string && !item.GetType().IsPrimitive && !item.GetType().IsEnum)
                    Walk(item, $"{path}{prop.Name}[{i}].", errors);
                i++;
            }
        }
    }
}
