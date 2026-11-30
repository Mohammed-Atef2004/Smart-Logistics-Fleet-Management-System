using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AlignUserSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The soft-delete timestamp now comes from Entity<TId>.DeletedAtUtc
            // and is mapped to the historical "DeletedAt" column. Preserve any
            // value that may have landed in the duplicate column before it is
            // removed (the column was never written by the old code, so this is
            // a defensive no-op in practice).
            migrationBuilder.Sql(
                """
                UPDATE DomainUsers
                SET DeletedAt = DeletedAtUtc
                WHERE DeletedAt IS NULL AND DeletedAtUtc IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "DeletedAtUtc",
                table: "DomainUsers");

            // UserRole.Student/Instructor were leftovers from the original
            // educational platform. The enum members are now Customer/Dispatcher
            // (same numeric values), so the ASP.NET Identity role names must
            // follow. The Identity tables are not managed by these migrations,
            // hence the guard.
            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'AspNetRoles', N'U') IS NOT NULL
                BEGIN
                    UPDATE AspNetRoles
                    SET Name = N'Customer', NormalizedName = N'CUSTOMER'
                    WHERE Name = N'Student';

                    UPDATE AspNetRoles
                    SET Name = N'Dispatcher', NormalizedName = N'DISPATCHER'
                    WHERE Name = N'Instructor';
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAtUtc",
                table: "DomainUsers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE DomainUsers
                SET DeletedAtUtc = DeletedAt
                WHERE DeletedAtUtc IS NULL AND DeletedAt IS NOT NULL;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'AspNetRoles', N'U') IS NOT NULL
                BEGIN
                    UPDATE AspNetRoles
                    SET Name = N'Student', NormalizedName = N'STUDENT'
                    WHERE Name = N'Customer';

                    UPDATE AspNetRoles
                    SET Name = N'Instructor', NormalizedName = N'INSTRUCTOR'
                    WHERE Name = N'Dispatcher';
                END;
                """);
        }
    }
}
