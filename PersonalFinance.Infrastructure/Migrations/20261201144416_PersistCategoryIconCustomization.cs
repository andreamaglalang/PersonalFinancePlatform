using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonalFinance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PersistCategoryIconCustomization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IconKey",
                table: "Categories",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Categories_IconKey",
                table: "Categories",
                sql: "[IconKey] IS NULL OR ([IconKey] COLLATE Latin1_General_100_BIN2 = '~auto' AND DATALENGTH([IconKey]) = 10) OR ([IconKey] COLLATE Latin1_General_100_BIN2 IN ('food','coffee','cocktail','apple','cart','bag','shirt','gift','scissors','bus','car','plane','fuel','house','sofa','bolt','drop','wifi','brief','trend','wallet','card','coins','trophy','cap','book','edit','heart','pulse','pill','dumbbell','gamepad','music','film','headphones','paw','leaf','sun','star','users','phone','laptop','tag','dots') AND [IconKey] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^a-z]%')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Categories_IconKey",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "IconKey",
                table: "Categories");
        }
    }
}
