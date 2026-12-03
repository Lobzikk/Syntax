using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Server.Migrations;

/// <inheritdoc />
public partial class _20261203184843_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Files",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "text", nullable: false),
                Path = table.Column<string>(type: "text", nullable: false),
                Size = table.Column<long>(type: "bigint", nullable: false),
                StoragePath = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Files", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Tags",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "text", nullable: false),
                Color = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tags", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "FileLinks",
            columns: table => new
            {
                FileAId = table.Column<int>(type: "integer", nullable: false),
                FileBId = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FileLinks", x => new { x.FileAId, x.FileBId });
                table.CheckConstraint("CK_FileLinks_Ordered", "\"FileAId\" < \"FileBId\"");
                table.ForeignKey(
                    name: "FK_FileLinks_Files_FileAId",
                    column: x => x.FileAId,
                    principalTable: "Files",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_FileLinks_Files_FileBId",
                    column: x => x.FileBId,
                    principalTable: "Files",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "FileEntityTagEntity",
            columns: table => new
            {
                FileEntityId = table.Column<int>(type: "integer", nullable: false),
                TagsId = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FileEntityTagEntity", x => new { x.FileEntityId, x.TagsId });
                table.ForeignKey(
                    name: "FK_FileEntityTagEntity_Files_FileEntityId",
                    column: x => x.FileEntityId,
                    principalTable: "Files",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_FileEntityTagEntity_Tags_TagsId",
                    column: x => x.TagsId,
                    principalTable: "Tags",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_FileEntityTagEntity_TagsId",
            table: "FileEntityTagEntity",
            column: "TagsId");

        migrationBuilder.CreateIndex(
            name: "IX_FileLinks_FileBId",
            table: "FileLinks",
            column: "FileBId");

        migrationBuilder.CreateIndex(
            name: "IX_Files_Path_Name",
            table: "Files",
            columns: new[] { "Path", "Name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Tags_Name",
            table: "Tags",
            column: "Name",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "FileEntityTagEntity");

        migrationBuilder.DropTable(
            name: "FileLinks");

        migrationBuilder.DropTable(
            name: "Tags");

        migrationBuilder.DropTable(
            name: "Files");
    }
}
