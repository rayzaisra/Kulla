using System.ComponentModel.DataAnnotations;

namespace Kulla.Domain.Entities;

public partial class um_group_module : BaseEntity
{
    [StringLength(50)]
    public string group_module_id { get; set; } = string.Empty;

    [StringLength(20)]
    public string group_id { get; set; } = string.Empty;

    [StringLength(50)]
    public string module_id { get; set; } = string.Empty;
}
