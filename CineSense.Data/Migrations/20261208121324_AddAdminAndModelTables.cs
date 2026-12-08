using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CineSense.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminAndModelTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ModelSurumleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ModelTipi = table.Column<string>(type: "TEXT", nullable: false),
                    Surum = table.Column<string>(type: "TEXT", nullable: false),
                    Accuracy = table.Column<double>(type: "REAL", nullable: true),
                    F1Skoru = table.Column<double>(type: "REAL", nullable: true),
                    Rmse = table.Column<double>(type: "REAL", nullable: true),
                    Mae = table.Column<double>(type: "REAL", nullable: true),
                    VeriSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    EgitimTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModelSurumleri", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SistemLoglari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Seviye = table.Column<string>(type: "TEXT", nullable: false),
                    Islem = table.Column<string>(type: "TEXT", nullable: false),
                    Mesaj = table.Column<string>(type: "TEXT", nullable: false),
                    Tarih = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SistemLoglari", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ModelSurumleri");

            migrationBuilder.DropTable(
                name: "SistemLoglari");
        }
    }
}
