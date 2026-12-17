using System.ComponentModel.DataAnnotations;
namespace Application.Common.Options;

public class ClientOptions
{
    public const string SectionName = "Client";
    [Required, Url] public string Url { get; set; } = null!;
}
