namespace Kulla.Application.DTOs.Auth;

/// <summary>P2-08: modul Workspace untuk GET api/auth/my-modules (WSP-002).</summary>
public class WorkspaceModuleDto
{
    public string ModuleId { get; set; } = string.Empty;
    public string ModuleCode { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string? ModuleIcon { get; set; }
    public string? ModuleUrl { get; set; }
    public int Order { get; set; }
}
