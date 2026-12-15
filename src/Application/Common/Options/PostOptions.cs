using System.ComponentModel.DataAnnotations;
namespace Application.Common.Options;

public class PostOptions
{
    public const string SectionName = "PostOptions";
    [Range(1, 3650)] public int TopPostsRangeDays { get; set; }
}
