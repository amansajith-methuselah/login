using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityServer.Migrations
{
    /// <inheritdoc />
    public partial class AddMultiTenancy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Tables and columns already created manually via SQL scripts
            // This migration just records the schema state in EF Core
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Manual rollback required if needed
            // DROP INDEX IX_AspNetUsers_TenantId ON AspNetUsers;
            // ALTER TABLE AspNetUsers DROP COLUMN TenantId;
            // DROP TABLE Tenants;
        }
    }
}
