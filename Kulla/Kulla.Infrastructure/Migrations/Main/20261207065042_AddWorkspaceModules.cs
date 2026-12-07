using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kulla.Infrastructure.Migrations.Main
{
    /// <inheritdoc />
    public partial class AddWorkspaceModules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "module_id",
                table: "um_menu",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "um_group_module",
                columns: table => new
                {
                    group_module_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    group_id = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    module_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: true),
                    created_by = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    created_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    modified_by = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    modified_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    deleted_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    status_approval = table.Column<int>(type: "int", nullable: true),
                    is_locked = table.Column<bool>(type: "bit", nullable: true),
                    is_default = table.Column<bool>(type: "bit", nullable: true),
                    approved_by = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    approved_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    approval_type_id = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_um_group_module", x => x.group_module_id);
                });

            migrationBuilder.CreateTable(
                name: "um_module",
                columns: table => new
                {
                    module_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    module_code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    module_name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    module_icon = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    module_url = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    order = table.Column<int>(type: "int", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: true),
                    created_by = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    created_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    modified_by = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    modified_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    deleted_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    status_approval = table.Column<int>(type: "int", nullable: true),
                    is_locked = table.Column<bool>(type: "bit", nullable: true),
                    is_default = table.Column<bool>(type: "bit", nullable: true),
                    approved_by = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    approved_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    approval_type_id = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_um_module", x => x.module_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_um_menu_module_id",
                table: "um_menu",
                column: "module_id");

            migrationBuilder.CreateIndex(
                name: "IX_um_group_module_group_id_module_id",
                table: "um_group_module",
                columns: new[] { "group_id", "module_id" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_um_menu_um_module_module_id",
                table: "um_menu",
                column: "module_id",
                principalTable: "um_module",
                principalColumn: "module_id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_um_menu_um_module_module_id",
                table: "um_menu");

            migrationBuilder.DropTable(
                name: "um_group_module");

            migrationBuilder.DropTable(
                name: "um_module");

            migrationBuilder.DropIndex(
                name: "IX_um_menu_module_id",
                table: "um_menu");

            migrationBuilder.DropColumn(
                name: "module_id",
                table: "um_menu");
        }
    }
}
