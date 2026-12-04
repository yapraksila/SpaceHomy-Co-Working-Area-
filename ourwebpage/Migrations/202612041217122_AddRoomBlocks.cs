namespace ourwebpage.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddRoomBlocks : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.RoomBlock",
                c => new
                    {
                        RoomBlockId = c.Int(nullable: false, identity: true),
                        FacilityId = c.Int(nullable: false),
                        BlockDate = c.DateTime(nullable: false),
                        StartTime = c.Time(nullable: false, precision: 7),
                        EndTime = c.Time(nullable: false, precision: 7),
                        Reason = c.String(nullable: false, maxLength: 50),
                        Note = c.String(maxLength: 250),
                    })
                .PrimaryKey(t => t.RoomBlockId)
                .ForeignKey("dbo.Facility", t => t.FacilityId, cascadeDelete: true)
                .Index(t => t.FacilityId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.RoomBlock", "FacilityId", "dbo.Facility");
            DropIndex("dbo.RoomBlock", new[] { "FacilityId" });
            DropTable("dbo.RoomBlock");
        }
    }
}
