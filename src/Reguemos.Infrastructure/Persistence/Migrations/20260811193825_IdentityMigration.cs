using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reguemos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IdentityMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RegutbRol",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegutbRol", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RegutbUsuario",
                columns: table => new
                {
                    Usua_Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Usua_Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Ciu_Id = table.Column<int>(type: "int", nullable: true),
                    Usua_FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Usua_FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Usua_FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Usua_Activo = table.Column<bool>(type: "bit", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegutbUsuario", x => x.Usua_Id);
                    table.ForeignKey(
                        name: "FK_RegutbUsuario_RegutbCiudad_Ciu_Id",
                        column: x => x.Ciu_Id,
                        principalTable: "RegutbCiudad",
                        principalColumn: "Ciu_Id");
                });

            migrationBuilder.CreateTable(
                name: "RegutbRolClaim",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegutbRolClaim", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegutbRolClaim_RegutbRol_RoleId",
                        column: x => x.RoleId,
                        principalTable: "RegutbRol",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegutbUsuarioClaim",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegutbUsuarioClaim", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegutbUsuarioClaim_RegutbUsuario_UserId",
                        column: x => x.UserId,
                        principalTable: "RegutbUsuario",
                        principalColumn: "Usua_Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegutbUsuarioLogin",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegutbUsuarioLogin", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_RegutbUsuarioLogin_RegutbUsuario_UserId",
                        column: x => x.UserId,
                        principalTable: "RegutbUsuario",
                        principalColumn: "Usua_Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegutbUsuarioRol",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegutbUsuarioRol", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_RegutbUsuarioRol_RegutbRol_RoleId",
                        column: x => x.RoleId,
                        principalTable: "RegutbRol",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RegutbUsuarioRol_RegutbUsuario_UserId",
                        column: x => x.UserId,
                        principalTable: "RegutbUsuario",
                        principalColumn: "Usua_Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegutbUsuarioToken",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegutbUsuarioToken", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_RegutbUsuarioToken_RegutbUsuario_UserId",
                        column: x => x.UserId,
                        principalTable: "RegutbUsuario",
                        principalColumn: "Usua_Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "RegutbRol",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RegutbRolClaim_RoleId",
                table: "RegutbRolClaim",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "RegutbUsuario",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_RegutbUsuario_Ciu_Id",
                table: "RegutbUsuario",
                column: "Ciu_Id");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "RegutbUsuario",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RegutbUsuarioClaim_UserId",
                table: "RegutbUsuarioClaim",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_RegutbUsuarioLogin_UserId",
                table: "RegutbUsuarioLogin",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_RegutbUsuarioRol_RoleId",
                table: "RegutbUsuarioRol",
                column: "RoleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RegutbRolClaim");

            migrationBuilder.DropTable(
                name: "RegutbUsuarioClaim");

            migrationBuilder.DropTable(
                name: "RegutbUsuarioLogin");

            migrationBuilder.DropTable(
                name: "RegutbUsuarioRol");

            migrationBuilder.DropTable(
                name: "RegutbUsuarioToken");

            migrationBuilder.DropTable(
                name: "RegutbRol");

            migrationBuilder.DropTable(
                name: "RegutbUsuario");
        }
    }
}
