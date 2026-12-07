using System.ComponentModel.DataAnnotations;

namespace Kulla.Domain.Entities;

public partial class um_module : BaseEntity
{
    [StringLength(50)]
    public string module_id { get; set; } = string.Empty;

    [StringLength(10)]
    public string module_code { get; set; } = string.Empty;

    [StringLength(50)]
    public string module_name { get; set; } = string.Empty;

    [StringLength(50)]
    public string? module_icon { get; set; }

    [StringLength(255)]
    public string? module_url { get; set; }

    public int order { get; set; }
}
