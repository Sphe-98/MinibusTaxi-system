namespace MinibusTaxiSystem.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class InitialCreate : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Drivers",
                c => new
                    {
                        DriverId = c.Int(nullable: false, identity: true),
                        FullName = c.String(nullable: false, maxLength: 100),
                        LicenseNumber = c.String(nullable: false, maxLength: 20),
                        Phone = c.String(nullable: false, maxLength: 15),
                        Email = c.String(nullable: false),
                        DriverPicture = c.String(),
                        IsActive = c.Boolean(nullable: false),
                        UserId = c.String(maxLength: 128),
                    })
                .PrimaryKey(t => t.DriverId)
                .ForeignKey("dbo.AspNetUsers", t => t.UserId)
                .Index(t => t.UserId);
            
            CreateTable(
                "dbo.AspNetUsers",
                c => new
                    {
                        Id = c.String(nullable: false, maxLength: 128),
                        FirstName = c.String(nullable: false, maxLength: 100),
                        LastName = c.String(nullable: false, maxLength: 100),
                        Phone = c.String(maxLength: 20),
                        ProfilePicture = c.String(),
                        Email = c.String(maxLength: 256),
                        EmailConfirmed = c.Boolean(nullable: false),
                        PasswordHash = c.String(),
                        SecurityStamp = c.String(),
                        PhoneNumber = c.String(),
                        PhoneNumberConfirmed = c.Boolean(nullable: false),
                        TwoFactorEnabled = c.Boolean(nullable: false),
                        LockoutEndDateUtc = c.DateTime(),
                        LockoutEnabled = c.Boolean(nullable: false),
                        AccessFailedCount = c.Int(nullable: false),
                        UserName = c.String(nullable: false, maxLength: 256),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.UserName, unique: true, name: "UserNameIndex");
            
            CreateTable(
                "dbo.AspNetUserClaims",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserId = c.String(nullable: false, maxLength: 128),
                        ClaimType = c.String(),
                        ClaimValue = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.AspNetUsers", t => t.UserId, cascadeDelete: true)
                .Index(t => t.UserId);
            
            CreateTable(
                "dbo.AspNetUserLogins",
                c => new
                    {
                        LoginProvider = c.String(nullable: false, maxLength: 128),
                        ProviderKey = c.String(nullable: false, maxLength: 128),
                        UserId = c.String(nullable: false, maxLength: 128),
                    })
                .PrimaryKey(t => new { t.LoginProvider, t.ProviderKey, t.UserId })
                .ForeignKey("dbo.AspNetUsers", t => t.UserId, cascadeDelete: true)
                .Index(t => t.UserId);
            
            CreateTable(
                "dbo.AspNetUserRoles",
                c => new
                    {
                        UserId = c.String(nullable: false, maxLength: 128),
                        RoleId = c.String(nullable: false, maxLength: 128),
                    })
                .PrimaryKey(t => new { t.UserId, t.RoleId })
                .ForeignKey("dbo.AspNetUsers", t => t.UserId, cascadeDelete: true)
                .ForeignKey("dbo.AspNetRoles", t => t.RoleId, cascadeDelete: true)
                .Index(t => t.UserId)
                .Index(t => t.RoleId);
            
            CreateTable(
                "dbo.Owners",
                c => new
                    {
                        OwnerId = c.Int(nullable: false, identity: true),
                        FullName = c.String(nullable: false, maxLength: 100),
                        Phone = c.String(nullable: false, maxLength: 15),
                        Email = c.String(nullable: false),
                        Address = c.String(maxLength: 200),
                        UserId = c.String(maxLength: 128),
                    })
                .PrimaryKey(t => t.OwnerId)
                .ForeignKey("dbo.AspNetUsers", t => t.UserId)
                .Index(t => t.UserId);
            
            CreateTable(
                "dbo.AspNetRoles",
                c => new
                    {
                        Id = c.String(nullable: false, maxLength: 128),
                        Name = c.String(nullable: false, maxLength: 256),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.Name, unique: true, name: "RoleNameIndex");
            
            CreateTable(
                "dbo.Taxis",
                c => new
                    {
                        TaxiId = c.Int(nullable: false, identity: true),
                        RegistrationNumber = c.String(nullable: false, maxLength: 20),
                        Make = c.String(nullable: false, maxLength: 50),
                        Model = c.String(nullable: false, maxLength: 50),
                        Year = c.Int(nullable: false),
                        Capacity = c.Int(nullable: false),
                        Color = c.String(maxLength: 50),
                        TaxiPicture = c.String(),
                        IsAvailable = c.Boolean(nullable: false),
                        DriverId = c.Int(nullable: false),
                        OwnerId = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.TaxiId)
                .ForeignKey("dbo.Drivers", t => t.DriverId, cascadeDelete: true)
                .ForeignKey("dbo.Owners", t => t.OwnerId, cascadeDelete: true)
                .Index(t => t.DriverId)
                .Index(t => t.OwnerId);
            
            CreateTable(
                "dbo.TripCharges",
                c => new
                    {
                        TripChargeId = c.Int(nullable: false, identity: true),
                        TripRequestId = c.Int(nullable: false),
                        Amount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        ChargeBreakdown = c.String(maxLength: 500),
                        Status = c.String(nullable: false),
                        RejectionReason = c.String(),
                        ChargedDate = c.DateTime(nullable: false),
                        ResponseDate = c.DateTime(),
                    })
                .PrimaryKey(t => t.TripChargeId)
                .ForeignKey("dbo.TripRequests", t => t.TripRequestId, cascadeDelete: true)
                .Index(t => t.TripRequestId);
            
            CreateTable(
                "dbo.TripRequests",
                c => new
                    {
                        TripRequestId = c.Int(nullable: false, identity: true),
                        CustomerName = c.String(nullable: false, maxLength: 100),
                        CustomerEmail = c.String(nullable: false),
                        CustomerPhone = c.String(nullable: false, maxLength: 15),
                        PickupLocation = c.String(nullable: false, maxLength: 200),
                        Destination = c.String(nullable: false, maxLength: 200),
                        RequestedDate = c.DateTime(nullable: false),
                        NumberOfPeople = c.Int(nullable: false),
                        SpecialRequirements = c.String(),
                        TaxiId = c.Int(),
                        DriverId = c.Int(),
                        Status = c.String(nullable: false),
                        RejectionReason = c.String(),
                        AssignedDate = c.DateTime(),
                        ResponseDate = c.DateTime(),
                        CreatedDate = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.TripRequestId)
                .ForeignKey("dbo.Drivers", t => t.DriverId)
                .ForeignKey("dbo.Taxis", t => t.TaxiId)
                .Index(t => t.TaxiId)
                .Index(t => t.DriverId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.TripCharges", "TripRequestId", "dbo.TripRequests");
            DropForeignKey("dbo.TripRequests", "TaxiId", "dbo.Taxis");
            DropForeignKey("dbo.TripRequests", "DriverId", "dbo.Drivers");
            DropForeignKey("dbo.Taxis", "OwnerId", "dbo.Owners");
            DropForeignKey("dbo.Taxis", "DriverId", "dbo.Drivers");
            DropForeignKey("dbo.AspNetUserRoles", "RoleId", "dbo.AspNetRoles");
            DropForeignKey("dbo.Owners", "UserId", "dbo.AspNetUsers");
            DropForeignKey("dbo.Drivers", "UserId", "dbo.AspNetUsers");
            DropForeignKey("dbo.AspNetUserRoles", "UserId", "dbo.AspNetUsers");
            DropForeignKey("dbo.AspNetUserLogins", "UserId", "dbo.AspNetUsers");
            DropForeignKey("dbo.AspNetUserClaims", "UserId", "dbo.AspNetUsers");
            DropIndex("dbo.TripRequests", new[] { "DriverId" });
            DropIndex("dbo.TripRequests", new[] { "TaxiId" });
            DropIndex("dbo.TripCharges", new[] { "TripRequestId" });
            DropIndex("dbo.Taxis", new[] { "OwnerId" });
            DropIndex("dbo.Taxis", new[] { "DriverId" });
            DropIndex("dbo.AspNetRoles", "RoleNameIndex");
            DropIndex("dbo.Owners", new[] { "UserId" });
            DropIndex("dbo.AspNetUserRoles", new[] { "RoleId" });
            DropIndex("dbo.AspNetUserRoles", new[] { "UserId" });
            DropIndex("dbo.AspNetUserLogins", new[] { "UserId" });
            DropIndex("dbo.AspNetUserClaims", new[] { "UserId" });
            DropIndex("dbo.AspNetUsers", "UserNameIndex");
            DropIndex("dbo.Drivers", new[] { "UserId" });
            DropTable("dbo.TripRequests");
            DropTable("dbo.TripCharges");
            DropTable("dbo.Taxis");
            DropTable("dbo.AspNetRoles");
            DropTable("dbo.Owners");
            DropTable("dbo.AspNetUserRoles");
            DropTable("dbo.AspNetUserLogins");
            DropTable("dbo.AspNetUserClaims");
            DropTable("dbo.AspNetUsers");
            DropTable("dbo.Drivers");
        }
    }
}
