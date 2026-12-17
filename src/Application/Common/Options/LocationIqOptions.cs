using System.ComponentModel.DataAnnotations;
namespace Application.Common.Options;

public class LocationIqOptions
{
    public const string SectionName = "LocationIQ";
    [Required] public string ApiKey { get; set; } = null!;
}
