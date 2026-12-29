using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampSingle.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddMediaAssetBlobName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BlobName",
                table: "MediaAssets",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BlobName",
                table: "MediaAssets");
        }
    }
}
