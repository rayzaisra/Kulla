using Microsoft.EntityFrameworkCore;

using Kulla.Domain.Entities;
using Kulla.Domain.Enums;

namespace Kulla.Infrastructure.Data;

public static class MenuSeeder
{
    private const string DocumentationUnique = "DOC";
    private const string DocumentationPageUnique = "DOC-FLOW";
    private const string DocumentationPageRoute = "/dashboard/documentation/framework-flows";
    private const string DocumentationComponent = "Kulla.Shared.Pages.Documentation.FrameworkFlows, Kulla.Shared";

    private static readonly (string Code, string Name)[] Icons =
    {
        ("Settings", "Settings"),
        ("EmojiPeople", "Emoji People"),
        ("Groups", "Groups"),
        ("Hail", "Hail"),
        ("MenuBook", "Menu Book"),
        ("AdminPanelSettings", "Admin Panel Settings"),
        ("FormatListBulleted", "Format List Bulleted"),
        ("Checklist", "Checklist"),
        ("AddModerator", "Add Moderator"),
        ("GppGood", "GPP Good"),
        ("Flag", "Flag"),
        ("PinDrop", "Pin Drop"),
        ("Science", "Science"),
        ("Email", "Email"),
    };

    private static readonly (string Unique, string Name, string? Url, string Level, string Parent, string Icon, int Order, string? Component)[] Menus =
    {
        ("MNT", "Setting", null, "A", "", "Settings", 1, null),

        ("MNT-USER", "User Maintenance", null, "B", "MNT", "EmojiPeople", 1, null),
        ("MNT-GRP", "Group Maintenance", null, "B", "MNT", "Groups", 2, null),
        ("MNT-ROLE", "Role Maintenance", null, "B", "MNT", "Hail", 3, null),
        ("MNT-MENU", "Menu Maintenance", null, "B", "MNT", "MenuBook", 4, null),
        ("MNT-PARAM", "Parameter Maintenance", null, "B", "MNT", "AdminPanelSettings", 5, null),
        ("MNT-DEMO", "Demo Screens", null, "B", "MNT", "Science", 6, null),

        ("MNT-USER-LST", "List", "/dashboard/maintenance/user-list", "D", "MNT-USER", "FormatListBulleted", 1, "Kulla.Shared.Pages.Maintenance.UserList, Kulla.Shared"),
        ("MNT-USER-APR", "Approval", "/dashboard/maintenance/user-approval", "D", "MNT-USER", "Checklist", 2, "Kulla.Shared.Pages.Maintenance.UserApproval, Kulla.Shared"),
        ("MNT-USER-FLAG", "User Flag", "/dashboard/maintenance/user-flag", "D", "MNT-USER", "Flag", 3, "Kulla.Shared.Pages.Maintenance.UserFlag, Kulla.Shared"),

        ("MNT-GRP-LST", "List", "/dashboard/maintenance/group-list", "D", "MNT-GRP", "FormatListBulleted", 1, "Kulla.Shared.Pages.Maintenance.GroupList, Kulla.Shared"),
        ("MNT-GRP-APR", "Approval", "/dashboard/maintenance/group-approval", "D", "MNT-GRP", "Checklist", 2, "Kulla.Shared.Pages.Maintenance.GroupApproval, Kulla.Shared"),

        ("MNT-ROLE-LST", "List", "/dashboard/maintenance/role-list", "D", "MNT-ROLE", "FormatListBulleted", 1, "Kulla.Shared.Pages.Maintenance.RoleList, Kulla.Shared"),
        ("MNT-ROLE-APR", "Approval", "/dashboard/maintenance/role-approval", "D", "MNT-ROLE", "Checklist", 2, "Kulla.Shared.Pages.Maintenance.RoleApproval, Kulla.Shared"),

        ("MNT-MENU-LST", "List", "/dashboard/maintenance/menu-list", "D", "MNT-MENU", "FormatListBulleted", 1, "Kulla.Shared.Pages.Maintenance.MenuList, Kulla.Shared"),
        ("MNT-MENU-APR", "Approval", "/dashboard/maintenance/menu-approval", "D", "MNT-MENU", "Checklist", 2, "Kulla.Shared.Pages.Maintenance.MenuApproval, Kulla.Shared"),
        ("MNT-MENU-MAP", "Mapping Menu", "/dashboard/maintenance/menu-map", "D", "MNT-MENU", "PinDrop", 3, "Kulla.Shared.Pages.Maintenance.MenuMap, Kulla.Shared"),

        ("MNT-PARAM-MKR", "Maker", "/dashboard/maintenance/parameter-system/maker", "D", "MNT-PARAM", "AddModerator", 1, "Kulla.Shared.Pages.Maintenance.Parameter.ParameterSystem, Kulla.Shared"),
        ("MNT-PARAM-APR", "Approval", "/dashboard/maintenance/parameter-system/approval", "D", "MNT-PARAM", "GppGood", 2, "Kulla.Shared.Pages.Maintenance.Parameter.ParameterSystem, Kulla.Shared"),

        ("MNT-DEMO-VAL", "Default Value", "SM-DEFAULT-VALUE", "D", "MNT-DEMO", "FormatListBulleted", 1, "DynamicScreen"),
        ("MNT-DEMO-URL", "URL Demo", "SM-URL-DEMO", "D", "MNT-DEMO", "PinDrop", 2, "DynamicScreen"),
    };

    public static async Task SeedAsync(KullaDbContext context, CancellationToken cancellationToken = default)
    {
        await EnsureDocumentationMenuAsync(context, cancellationToken);

        if (await context.um_menu.AnyAsync(e => e.menu_unique == "MNT", cancellationToken))
        {
            await RemoveEmailMenusAsync(context, cancellationToken);
            return;
        }

        foreach (var icon in Icons)
        {
            if (!await context.enum_menu_icon.AnyAsync(e => e.menu_icon_code == icon.Code, cancellationToken))
            {
                await context.enum_menu_icon.AddAsync(new enum_menu_icon
                {
                    menu_icon_code = icon.Code,
                    menu_icon_name = icon.Name,
                    menu_icon_name_alternate = null,
                }, cancellationToken);
            }
        }

        var now = DateTime.Now;
        var menuEntities = new Dictionary<string, um_menu>();

        foreach (var item in Menus)
        {
            var entity = new um_menu
            {
                menu_unique = item.Unique,
                menu_name = item.Name,
                menu_url = item.Url,
                parent_level_id = item.Level,
                menu_unique_parent = item.Parent,
                menu_icon = item.Icon,
                order_seq = item.Order,
                component_type = item.Component,
                statusApproval = Const.StatusApproval.APPROVED,
                isActive = true,
                isDeleted = false,
                isLocked = false,
                isDefault = false,
                createdBy = "system",
                createdDate = now,
            };

            menuEntities[item.Unique] = entity;
            await context.um_menu.AddAsync(entity, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);

        foreach (var menu in menuEntities.Values)
        {
            await context.um_group_menu.AddAsync(new um_group_menu
            {
                group_id = Const.DEFAULT_GROUP_ID_ADMINISTRATOR_CODE,
                menu_id = menu.id,
                statusApproval = Const.StatusApproval.APPROVED,
                isActive = true,
                isDeleted = false,
                isLocked = false,
                isDefault = false,
                createdBy = "system",
                createdDate = now,
            }, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsureDocumentationMenuAsync(
        KullaDbContext context,
        CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        var root = await context.um_menu
            .FirstOrDefaultAsync(e => e.menu_unique == DocumentationUnique, cancellationToken);

        if (root == null)
        {
            root = new um_menu
            {
                menu_unique = DocumentationUnique,
                menu_name = "Docs",
                parent_level_id = "A",
                menu_unique_parent = string.Empty,
                menu_icon = "MenuBook",
                order_seq = 2,
                statusApproval = Const.StatusApproval.APPROVED,
                isActive = true,
                isDeleted = false,
                isLocked = false,
                isDefault = false,
                createdBy = "system",
                createdDate = now,
            };

            await context.um_menu.AddAsync(root, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
        else if (!string.Equals(root.menu_name, "Docs", StringComparison.Ordinal))
        {
            root.menu_name = "Docs";
        }

        var page = await context.um_menu
            .FirstOrDefaultAsync(e => e.menu_unique == DocumentationPageUnique, cancellationToken);

        if (page == null)
        {
            page = new um_menu
            {
                menu_unique = DocumentationPageUnique,
                menu_name = "Framework Flows",
                menu_url = DocumentationPageRoute,
                parent_level_id = "D",
                menu_unique_parent = DocumentationUnique,
                menu_icon = "Description",
                order_seq = 1,
                component_type = DocumentationComponent,
                statusApproval = Const.StatusApproval.APPROVED,
                isActive = true,
                isDeleted = false,
                isLocked = false,
                isDefault = false,
                createdBy = "system",
                createdDate = now,
            };

            await context.um_menu.AddAsync(page, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }

        var groupIds = await context.um_group_app
            .Where(e => e.isActive != false && e.isDeleted != true)
            .Select(e => e.group_id)
            .ToListAsync(cancellationToken);

        var menuIds = new[] { root.id, page.id };
        var existing = await context.um_group_menu
            .Where(e => e.menu_id != null && menuIds.Contains(e.menu_id.Value))
            .Select(e => new { e.group_id, e.menu_id })
            .ToListAsync(cancellationToken);
        var existingPairs = existing
            .Select(e => (GroupId: e.group_id ?? string.Empty, MenuId: e.menu_id ?? 0))
            .ToHashSet();

        foreach (var groupId in groupIds)
        {
            foreach (var menuId in menuIds)
            {
                if (existingPairs.Contains((groupId, menuId)))
                {
                    continue;
                }

                await context.um_group_menu.AddAsync(new um_group_menu
                {
                    group_id = groupId,
                    menu_id = menuId,
                    statusApproval = Const.StatusApproval.APPROVED,
                    isActive = true,
                    isDeleted = false,
                    isLocked = false,
                    isDefault = false,
                    createdBy = "system",
                    createdDate = now,
                }, cancellationToken);
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task RemoveEmailMenusAsync(
        KullaDbContext context,
        CancellationToken cancellationToken)
    {
        var root = await context.um_menu
            .FirstOrDefaultAsync(e => e.menu_unique == "MNT-EMAIL", cancellationToken);
        if (root == null)
        {
            return;
        }

        var menuIds = new List<long> { root.id };
        var parentCodes = new List<string> { "MNT-EMAIL" };

        while (parentCodes.Count > 0)
        {
            var children = await context.um_menu
                .Where(e => e.menu_unique_parent != null && parentCodes.Contains(e.menu_unique_parent))
                .ToListAsync(cancellationToken);
            if (children.Count == 0)
            {
                break;
            }

            menuIds.AddRange(children.Select(e => e.id));
            parentCodes = children
                .Where(e => !string.IsNullOrWhiteSpace(e.menu_unique))
                .Select(e => e.menu_unique!)
                .ToList();
        }

        var mappings = await context.um_group_menu
            .Where(e => e.menu_id.HasValue && menuIds.Contains(e.menu_id.Value))
            .ToListAsync(cancellationToken);
        context.um_group_menu.RemoveRange(mappings);

        var menus = await context.um_menu
            .Where(e => menuIds.Contains(e.id))
            .ToListAsync(cancellationToken);
        context.um_menu.RemoveRange(menus);

        await context.SaveChangesAsync(cancellationToken);
    }
}
