using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Forum_App.Migrations
{
    
    public partial class PopulateExistingConversationIds : Migration
    {
        
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            
            migrationBuilder.Sql(
                "UPDATE [PrivateMessages] SET [ConversationId] = CAST([Id] AS NVARCHAR(100)) WHERE [ConversationId] = ''");
        }

        
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
