namespace VersioningAppBlazorServer.Components.Pages.Branches.Models;

public class BranchDto
{
    public int Id { get; set; } = -1;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public BranchDto? Parent { get; set; } = null;
    public List<BranchDto>? Childrens { get; set; } = null;
}
