using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Forum_App.Migrations
{
    
    public partial class AddConversationIdToPrivateMessages : Migration
    {
        
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ConversationId",
                table: "PrivateMessages",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_PrivateMessages_ConversationId_CreatedAt",
                table: "PrivateMessages",
                columns: new[] { "ConversationId", "CreatedAt" });
        }

        
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PrivateMessages_ConversationId_CreatedAt",
                table: "PrivateMessages");

            migrationBuilder.DropColumn(
                name: "ConversationId",
                table: "PrivateMessages");
        }
    }
}
