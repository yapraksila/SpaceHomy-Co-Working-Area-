namespace ourwebpage.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddContactReplies : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.ContactMessage", "ReplyMessage", c => c.String(maxLength: 4000));
            AddColumn("dbo.ContactMessage", "RepliedAt", c => c.DateTime());
        }
        
        public override void Down()
        {
            DropColumn("dbo.ContactMessage", "RepliedAt");
            DropColumn("dbo.ContactMessage", "ReplyMessage");
        }
    }
}
