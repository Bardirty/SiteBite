using System.ComponentModel.DataAnnotations;

namespace SiteBite.Api.DTOs;

public class CreateLinkRequest
{
    [Required]
    [Url]
    [MaxLength(2048)]
    public string OriginalUrl { get; set; } = string.Empty;
}