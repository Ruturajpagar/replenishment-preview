using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Replenishment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "allocation_runs",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    run_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    run_date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_allocation_runs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "gaps",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    allocation_run_id = table.Column<int>(type: "integer", nullable: false),
                    gap_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    store_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    brand = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    product_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    shortfall = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gaps", x => x.id);
                    table.CheckConstraint("ck_gaps_shortfall_not_negative", "shortfall >= 0");
                    table.ForeignKey(
                        name: "fk_gaps_allocation_runs_allocation_run_id",
                        column: x => x.allocation_run_id,
                        principalTable: "allocation_runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "allocation_batches",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    gap_id = table.Column<int>(type: "integer", nullable: false),
                    batch_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    units = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_allocation_batches", x => x.id);
                    table.CheckConstraint("ck_allocation_batches_units_not_negative", "units >= 0");
                    table.ForeignKey(
                        name: "fk_allocation_batches_gaps_gap_id",
                        column: x => x.gap_id,
                        principalTable: "gaps",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_allocation_batches_gap_id_batch_code",
                table: "allocation_batches",
                columns: new[] { "gap_id", "batch_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_allocation_runs_run_code",
                table: "allocation_runs",
                column: "run_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_allocation_runs_run_date_id",
                table: "allocation_runs",
                columns: new[] { "run_date", "id" },
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_gaps_allocation_run_id_gap_code",
                table: "gaps",
                columns: new[] { "allocation_run_id", "gap_code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "allocation_batches");

            migrationBuilder.DropTable(
                name: "gaps");

            migrationBuilder.DropTable(
                name: "allocation_runs");
        }
    }
}
