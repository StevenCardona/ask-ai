using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AskAI.Database.Migrations
{
    /// <inheritdoc />
    public partial class ConversationTagsListAndUpdatedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Hand-edited: the scaffold used invalid jsonb defaults ("" and -infinity).
            migrationBuilder.AlterColumn<string>(
                name: "tags",
                table: "conversations",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb",
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "conversations",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "conversations");

            migrationBuilder.AlterColumn<string>(
                name: "tags",
                table: "conversations",
                type: "jsonb",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "jsonb");
        }
    }
}
