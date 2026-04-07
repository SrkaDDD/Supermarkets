using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SUPERMARKETS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UnmatchedKolicinaDecimal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Account",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Username = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Password = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    Email = table.Column<string>(type: "varchar(70)", unicode: false, maxLength: 70, nullable: false),
                    Status = table.Column<bool>(type: "bit", nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: true),
                    City = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Account", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ActionLog",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LoginUsername = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ActionTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ActionType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ActionDescription = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    IsAdmin = table.Column<bool>(type: "bit", nullable: false),
                    RequestUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    ReferrerUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    ExecutionDurationMs = table.Column<int>(type: "int", nullable: true),
                    AdditionalData = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProductId = table.Column<int>(type: "int", nullable: true),
                    PriceId = table.Column<int>(type: "int", nullable: true),
                    PhotoId = table.Column<int>(type: "int", nullable: true),
                    CategoryId = table.Column<int>(type: "int", nullable: true),
                    InvoiceId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ActionLo__3214EC07D237209A", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Address",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Address = table.Column<string>(type: "nvarchar(189)", maxLength: 189, nullable: false),
                    City = table.Column<string>(type: "nvarchar(43)", maxLength: 43, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(43)", maxLength: 43, nullable: false),
                    PosatlCode = table.Column<string>(type: "nvarchar(43)", maxLength: 43, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Addresse__3213E83F8A763FC4", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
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
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LastName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    City = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Status = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Distributor",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(43)", maxLength: 43, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(189)", maxLength: 189, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Distribu__3214EC076569DB25", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Gradovi",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nazivGrada = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    drzava = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gradovi", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "IDEA_privremena_proizvodi",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    picture = table.Column<string>(type: "nvarchar(550)", maxLength: 550, nullable: true),
                    opis = table.Column<string>(type: "nvarchar(1050)", maxLength: 1050, nullable: true),
                    kategorija = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    datumUnosa = table.Column<DateTime>(type: "datetime", nullable: true),
                    CijenaPoKomadu = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    Popust = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    Kolicina = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    CijenaUkupno = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    ProductId = table.Column<int>(type: "int", nullable: true),
                    SellerId = table.Column<int>(type: "int", nullable: true),
                    SourceUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TimeOfInsert = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    Inserted = table.Column<bool>(type: "bit", nullable: true, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IDEA_privremena_proizvodi", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "IngredientsTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(650)", maxLength: 650, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngredientsTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Location",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Address = table.Column<string>(type: "nvarchar(189)", maxLength: 189, nullable: false),
                    City = table.Column<string>(type: "nvarchar(43)", maxLength: 43, nullable: false),
                    PostalCode = table.Column<string>(type: "nvarchar(43)", maxLength: 43, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(43)", maxLength: 43, nullable: false),
                    Region = table.Column<string>(type: "nvarchar(43)", maxLength: 43, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", nullable: true),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Location__3214EC07D33CEAAD", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Packaging",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TypeOfPackaging = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TypeOfWeight = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Weight = table.Column<decimal>(type: "decimal(7,2)", nullable: false),
                    TotalWeight = table.Column<decimal>(type: "decimal(7,2)", nullable: false),
                    NumberOfProductsInPackaging = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Packaging", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductCategory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Status = table.Column<bool>(type: "bit", nullable: false),
                    Picture = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    ParentId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Category__3213E83F870C2E3C", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Category_Category",
                        column: x => x.ParentId,
                        principalTable: "ProductCategory",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductManufacturer",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(43)", maxLength: 43, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(189)", maxLength: 189, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Manufacturer", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductNames",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DisplayName = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: false),
                    Name1 = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: true),
                    Name2 = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: true),
                    Name3 = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: true),
                    Name4 = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: true),
                    Name5 = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: true),
                    Name6 = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: true),
                    Name7 = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: true),
                    Name8 = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: true),
                    Name9 = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: true),
                    Name10 = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__productN__3213E83F41B68868", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReceiptRequest",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsProcessed = table.Column<bool>(type: "bit", nullable: false),
                    Processing = table.Column<bool>(type: "bit", nullable: false),
                    RetryCount = table.Column<int>(type: "int", nullable: true, defaultValue: 0),
                    LastAttemptDateTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    LoginUsername = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    InsertedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                    IPAddress = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ReceiptR__3214EC071D75003B", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Role",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "varchar(250)", unicode: false, maxLength: 250, nullable: false),
                    Status = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Role", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ScannedReceipts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Iic = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ScannedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScannedReceipts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Seller",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Seller__B5FAE31E137C6720", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SlideShow",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(1043)", maxLength: 1043, nullable: false),
                    Status = table.Column<bool>(type: "bit", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(189)", maxLength: 189, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__SlideSho__3213E83F4C1E90EB", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UnmatchedReceiptItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReceiptIic = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NazivProdavnice = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NazivStavke = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CijenaPoKomadu = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    RegularnaCijena = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Popust = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Kolicina = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Datum = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsMatched = table.Column<bool>(type: "bit", nullable: false),
                    MatchedProductId = table.Column<int>(type: "int", nullable: true),
                    MatchedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnmatchedReceiptItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FridgeRecipe",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountID = table.Column<int>(type: "int", nullable: true),
                    GoogleUserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GeneratedAt = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    Filter = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RecipeJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FridgeRecipe", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FridgeRecipe_Account_AccountID",
                        column: x => x.AccountID,
                        principalTable: "Account",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Invoice",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(89)", maxLength: 89, nullable: false),
                    Created = table.Column<DateTime>(type: "datetime", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: true),
                    AccountID = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(189)", maxLength: 189, nullable: true),
                    TotalCost = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    Discount = table.Column<decimal>(type: "decimal(7,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Invoice__3213E83F21526039", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Invoice_Account",
                        column: x => x.AccountID,
                        principalTable: "Account",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "UserAddresses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountID = table.Column<int>(type: "int", nullable: false),
                    AddressID = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__UserAddr__3213E83F4F66C5CB", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserAddresses_Account",
                        column: x => x.AccountID,
                        principalTable: "Account",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UserAddresses_Address",
                        column: x => x.AddressID,
                        principalTable: "Address",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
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
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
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
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FamilyGroup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    OwnerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    InviteCode = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FamilyGroup", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FamilyGroup_AspNetUsers_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Ingredients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    TypeID = table.Column<int>(type: "int", nullable: true),
                    Resource = table.Column<string>(type: "nchar(43)", fixedLength: true, maxLength: 43, nullable: true),
                    IngredientsDetails = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Ingredie__3213E83F15C2297A", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ingredients_IngredientsTypes",
                        column: x => x.TypeID,
                        principalTable: "IngredientsTypes",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Product",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductNameID = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<bool>(type: "bit", nullable: false),
                    Featured = table.Column<bool>(type: "bit", nullable: false),
                    ManufacturerID = table.Column<int>(type: "int", nullable: false),
                    PhotosID = table.Column<int>(type: "int", nullable: true),
                    DescriptionID = table.Column<int>(type: "int", nullable: true),
                    CategoryID = table.Column<int>(type: "int", nullable: false),
                    NutritionalValuesID = table.Column<int>(type: "int", nullable: true),
                    PackagingID = table.Column<int>(type: "int", nullable: true),
                    ExpireDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    loginUsername = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    insertDateTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    naMjeru = table.Column<bool>(type: "bit", nullable: true),
                    LowestDiscountPercent = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    IsEdible = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Product", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Product_Category",
                        column: x => x.CategoryID,
                        principalTable: "ProductCategory",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Product_Manufacturer",
                        column: x => x.ManufacturerID,
                        principalTable: "ProductManufacturer",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Product_Packaging",
                        column: x => x.PackagingID,
                        principalTable: "Packaging",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Product_ProductNames",
                        column: x => x.ProductNameID,
                        principalTable: "ProductNames",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductNameVariant",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductNameId = table.Column<int>(type: "int", nullable: false),
                    Variant = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NormalizedVariant = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductNameVariant", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductNameVariant_ProductName",
                        column: x => x.ProductNameId,
                        principalTable: "ProductNames",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RoleAccount",
                columns: table => new
                {
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    AccountId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoleAccount", x => new { x.RoleId, x.AccountId });
                    table.ForeignKey(
                        name: "FK_RoleAccount_Account",
                        column: x => x.AccountId,
                        principalTable: "Account",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RoleAccount_Role",
                        column: x => x.RoleId,
                        principalTable: "Role",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SellersLocations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SellerID = table.Column<int>(type: "int", nullable: false),
                    LocationID = table.Column<int>(type: "int", nullable: false),
                    WorkingTime = table.Column<string>(type: "nchar(10)", fixedLength: true, maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SellersLocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SellersLocations_Location",
                        column: x => x.LocationID,
                        principalTable: "Location",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SellersLocations_Seller",
                        column: x => x.SellerID,
                        principalTable: "Seller",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Store",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SellerID = table.Column<int>(type: "int", nullable: false),
                    LocationID = table.Column<int>(type: "int", nullable: true),
                    StoreName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    StoreType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ExternalSource = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ExternalStoreCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    WorkingTime = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PoslovnaJedinica = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Store", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Store_Location",
                        column: x => x.LocationID,
                        principalTable: "Location",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Store_Seller",
                        column: x => x.SellerID,
                        principalTable: "Seller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FamilyMember",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FamilyGroupId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Nickname = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Role = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "member"),
                    JoinedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FamilyMember", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FamilyMember_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FamilyMember_FamilyGroup_FamilyGroupId",
                        column: x => x.FamilyGroupId,
                        principalTable: "FamilyGroup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CartItem",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    SellerId = table.Column<int>(type: "int", nullable: true),
                    SellerName = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SessionId = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CartItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CartItem_Account",
                        column: x => x.UserId,
                        principalTable: "Account",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CartItem_Product",
                        column: x => x.ProductId,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Codes",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    QRCode = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Barcode = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    code = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Codes", x => x.id);
                    table.ForeignKey(
                        name: "FK_Codes_Product",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "InvoiceDetails",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceID = table.Column<int>(type: "int", nullable: false),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(7,2)", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(7,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__InvoiceD__3213E83F8776F8CE", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoiceDetails_Invoice",
                        column: x => x.InvoiceID,
                        principalTable: "Invoice",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InvoiceDetails_Product",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PlaningNextShopping",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    AccountID = table.Column<int>(type: "int", nullable: false),
                    DateRange = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__PlaningN__3213E83F575B50A7", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlaningNextShopping_Account",
                        column: x => x.AccountID,
                        principalTable: "Account",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PlaningNextShopping_Product",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PriceChase",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    AccountID = table.Column<int>(type: "int", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(7,2)", nullable: false),
                    ExpectedPrice = table.Column<decimal>(type: "decimal(7,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__PriceCha__3213E83FC0A0833E", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PriceChase_Account",
                        column: x => x.AccountID,
                        principalTable: "Account",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PriceChase_Product",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductAlcohol",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    AlcoholPercent = table.Column<decimal>(type: "decimal(7,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductAlcohol", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Alcohol_Product",
                        column: x => x.ProductId,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductAllergens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(2050)", maxLength: 2050, nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductAllergens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Allergens_Product",
                        column: x => x.ProductId,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductDescription",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    ShortDecription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LongDescription = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Descript__3214EC0779DF1A59", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductDescription_Product",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductDiscounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    SellerID = table.Column<int>(type: "int", nullable: false),
                    DiscountName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "decimal(7,2)", nullable: false),
                    OldPrice = table.Column<decimal>(type: "decimal(7,2)", nullable: false),
                    NewPrice = table.Column<decimal>(type: "decimal(7,2)", nullable: false),
                    DateStart = table.Column<DateTime>(type: "datetime", nullable: false),
                    TimeOfInsert = table.Column<DateTime>(type: "datetime", nullable: true),
                    DateEnd = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductDiscounts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductDiscounts_Product",
                        column: x => x.ProductId,
                        principalTable: "Product",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProductDiscounts_Seller",
                        column: x => x.SellerID,
                        principalTable: "Seller",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductDistributor",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    DistributorID = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductDistributor", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductDistributor_Distributor",
                        column: x => x.DistributorID,
                        principalTable: "Distributor",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProductDistributor_Product",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductIngredients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    IngredientsID = table.Column<int>(type: "int", nullable: false),
                    Percentage = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    Weight = table.Column<decimal>(type: "decimal(7,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductIngredients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductIngredients_Ingredients",
                        column: x => x.IngredientsID,
                        principalTable: "Ingredients",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProductIngredients_Product",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductNutritionalValues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: true),
                    Energy = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    Fat = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    SaturatedFattyAcids = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    UnSaturatedFattyAcids = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    Proteins = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    CarboHidrates = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    FromWichSugars = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    Fibers = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    Salt = table.Column<decimal>(type: "decimal(7,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Nutritio__3213E83F6F892F5D", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NutritionalValues_Product1",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductPhotos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<bool>(type: "bit", nullable: false),
                    Featured = table.Column<bool>(type: "bit", nullable: false),
                    Data = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    DataMobile = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    DataWeb = table.Column<byte[]>(type: "varbinary(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProductP__3214EC078B78FC05", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Photos_Product",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductSellerPriceHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    SellerID = table.Column<int>(type: "int", nullable: false),
                    TimeOfInsert = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(7,2)", nullable: false),
                    RegularPrice = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    SellerReportDropPercentage = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    StartPriceValidity = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndPriceValidity = table.Column<DateTime>(type: "datetime2", nullable: true),
                    loginUsername = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    insertDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PromotionType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    isActive = table.Column<bool>(type: "bit", nullable: true),
                    StoreId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductSellerPriceHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PriceHistory_Product",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PriceHistory_Seller",
                        column: x => x.SellerID,
                        principalTable: "Seller",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductSellerPriceHistoryForDiagram",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    SellerID = table.Column<int>(type: "int", nullable: false),
                    TimeOfInsert = table.Column<DateTime>(type: "datetime", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(7,2)", nullable: false),
                    SellerReportDropPercentage = table.Column<decimal>(type: "decimal(7,2)", nullable: false),
                    DateTillPriceIsValid = table.Column<DateTime>(type: "datetime", nullable: false),
                    RegularPrice = table.Column<decimal>(type: "decimal(7,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductSellerPriceHistoryForDiagram", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductSellerPriceHistoryForDiagram_Product",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProductSellerPriceHistoryForDiagram_Seller",
                        column: x => x.SellerID,
                        principalTable: "Seller",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductUrls",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    url1 = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: true),
                    url2 = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: true),
                    url3 = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: true),
                    url4 = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: true),
                    url5 = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: true),
                    url6 = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: true),
                    url7 = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: true),
                    url8 = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: true),
                    url9 = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: true),
                    url10 = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Urls", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Urls_Product",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ReceiptItemMappings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReceiptName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReceiptItemMappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReceiptItemMappings_Product_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SharedCartItem",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FamilyGroupId = table.Column<int>(type: "int", nullable: false),
                    AddedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(6,2)", nullable: false, defaultValue: 1m),
                    AddedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                    Note = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SharedCartItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SharedCartItem_AspNetUsers_AddedByUserId",
                        column: x => x.AddedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SharedCartItem_FamilyGroup_FamilyGroupId",
                        column: x => x.FamilyGroupId,
                        principalTable: "FamilyGroup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SharedCartItem_Product_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SimilarProducts",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    similarProductID = table.Column<int>(type: "int", nullable: false),
                    similarityOcjena = table.Column<decimal>(type: "decimal(7,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SimilarProducts", x => x.id);
                    table.ForeignKey(
                        name: "FK_SimilarProducts_Product",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SimilarProducts_Product_similarProductID",
                        column: x => x.similarProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "UserFridge",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountID = table.Column<int>(type: "int", nullable: true),
                    GoogleUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ProductID = table.Column<int>(type: "int", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(7,2)", nullable: true),
                    AddedDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    AddedFromQR = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NazivStavke = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    WeightType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserFridge", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserFridge_Account_AccountID",
                        column: x => x.AccountID,
                        principalTable: "Account",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UserFridge_Product_ProductID",
                        column: x => x.ProductID,
                        principalTable: "Product",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Account_email",
                table: "Account",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Account_username",
                table: "Account",
                column: "Username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "([NormalizedName] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "([NormalizedUserName] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_CartItem_ProductId",
                table: "CartItem",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_CartItem_UserId",
                table: "CartItem",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Codes_ProductID",
                table: "Codes",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_FamilyGroup_InviteCode",
                table: "FamilyGroup",
                column: "InviteCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FamilyGroup_OwnerId",
                table: "FamilyGroup",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_FamilyMember_FamilyGroupId",
                table: "FamilyMember",
                column: "FamilyGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_FamilyMember_UserId",
                table: "FamilyMember",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FridgeRecipe_AccountID",
                table: "FridgeRecipe",
                column: "AccountID");

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_TypeID",
                table: "Ingredients",
                column: "TypeID");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_AccountID",
                table: "Invoice",
                column: "AccountID");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceDetails_InvoiceID",
                table: "InvoiceDetails",
                column: "InvoiceID");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceDetails_ProductID",
                table: "InvoiceDetails",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_PlaningNextShopping_AccountID",
                table: "PlaningNextShopping",
                column: "AccountID");

            migrationBuilder.CreateIndex(
                name: "IX_PlaningNextShopping_ProductID",
                table: "PlaningNextShopping",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_PriceChase_AccountID",
                table: "PriceChase",
                column: "AccountID");

            migrationBuilder.CreateIndex(
                name: "IX_PriceChase_ProductID",
                table: "PriceChase",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_Product_CategoryID",
                table: "Product",
                column: "CategoryID");

            migrationBuilder.CreateIndex(
                name: "IX_Product_ManufacturerID",
                table: "Product",
                column: "ManufacturerID");

            migrationBuilder.CreateIndex(
                name: "IX_Product_PackagingID",
                table: "Product",
                column: "PackagingID");

            migrationBuilder.CreateIndex(
                name: "IX_Product_ProductNameID",
                table: "Product",
                column: "ProductNameID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductAlcohol_ProductId",
                table: "ProductAlcohol",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductAllergens_ProductId",
                table: "ProductAllergens",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductCategory_ParentId",
                table: "ProductCategory",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductDescription_ProductID",
                table: "ProductDescription",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductDiscounts_ProductId",
                table: "ProductDiscounts",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductDiscounts_SellerID",
                table: "ProductDiscounts",
                column: "SellerID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductDistributor_DistributorID",
                table: "ProductDistributor",
                column: "DistributorID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductDistributor_ProductID",
                table: "ProductDistributor",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductIngredients_IngredientsID",
                table: "ProductIngredients",
                column: "IngredientsID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductIngredients_ProductID",
                table: "ProductIngredients",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductNameVariant_ProductNameId",
                table: "ProductNameVariant",
                column: "ProductNameId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductNutritionalValues_ProductID",
                table: "ProductNutritionalValues",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductPhotos_ProductID",
                table: "ProductPhotos",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductSellerPriceHistory_ProductID",
                table: "ProductSellerPriceHistory",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductSellerPriceHistory_SellerID",
                table: "ProductSellerPriceHistory",
                column: "SellerID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductSellerPriceHistoryForDiagram_ProductID",
                table: "ProductSellerPriceHistoryForDiagram",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductSellerPriceHistoryForDiagram_SellerID",
                table: "ProductSellerPriceHistoryForDiagram",
                column: "SellerID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductUrls_ProductID",
                table: "ProductUrls",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_ReceiptItemMappings_ProductId",
                table: "ReceiptItemMappings",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ReceiptRequest_Url",
                table: "ReceiptRequest",
                column: "Url",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RoleAccount_AccountId",
                table: "RoleAccount",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_SellersLocations_LocationID",
                table: "SellersLocations",
                column: "LocationID");

            migrationBuilder.CreateIndex(
                name: "IX_SellersLocations_SellerID",
                table: "SellersLocations",
                column: "SellerID");

            migrationBuilder.CreateIndex(
                name: "IX_SharedCartItem_AddedByUserId",
                table: "SharedCartItem",
                column: "AddedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SharedCartItem_FamilyGroupId",
                table: "SharedCartItem",
                column: "FamilyGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_SharedCartItem_ProductId",
                table: "SharedCartItem",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_SimilarProducts_ProductID",
                table: "SimilarProducts",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_SimilarProducts_similarProductID",
                table: "SimilarProducts",
                column: "similarProductID");

            migrationBuilder.CreateIndex(
                name: "IX_Store_LocationID",
                table: "Store",
                column: "LocationID");

            migrationBuilder.CreateIndex(
                name: "IX_Store_SellerID",
                table: "Store",
                column: "SellerID");

            migrationBuilder.CreateIndex(
                name: "IX_UserAddresses_AccountID",
                table: "UserAddresses",
                column: "AccountID");

            migrationBuilder.CreateIndex(
                name: "IX_UserAddresses_AddressID",
                table: "UserAddresses",
                column: "AddressID");

            migrationBuilder.CreateIndex(
                name: "IX_UserFridge_AccountID",
                table: "UserFridge",
                column: "AccountID");

            migrationBuilder.CreateIndex(
                name: "IX_UserFridge_ProductID",
                table: "UserFridge",
                column: "ProductID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActionLog");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "CartItem");

            migrationBuilder.DropTable(
                name: "Codes");

            migrationBuilder.DropTable(
                name: "FamilyMember");

            migrationBuilder.DropTable(
                name: "FridgeRecipe");

            migrationBuilder.DropTable(
                name: "Gradovi");

            migrationBuilder.DropTable(
                name: "IDEA_privremena_proizvodi");

            migrationBuilder.DropTable(
                name: "InvoiceDetails");

            migrationBuilder.DropTable(
                name: "PlaningNextShopping");

            migrationBuilder.DropTable(
                name: "PriceChase");

            migrationBuilder.DropTable(
                name: "ProductAlcohol");

            migrationBuilder.DropTable(
                name: "ProductAllergens");

            migrationBuilder.DropTable(
                name: "ProductDescription");

            migrationBuilder.DropTable(
                name: "ProductDiscounts");

            migrationBuilder.DropTable(
                name: "ProductDistributor");

            migrationBuilder.DropTable(
                name: "ProductIngredients");

            migrationBuilder.DropTable(
                name: "ProductNameVariant");

            migrationBuilder.DropTable(
                name: "ProductNutritionalValues");

            migrationBuilder.DropTable(
                name: "ProductPhotos");

            migrationBuilder.DropTable(
                name: "ProductSellerPriceHistory");

            migrationBuilder.DropTable(
                name: "ProductSellerPriceHistoryForDiagram");

            migrationBuilder.DropTable(
                name: "ProductUrls");

            migrationBuilder.DropTable(
                name: "ReceiptItemMappings");

            migrationBuilder.DropTable(
                name: "ReceiptRequest");

            migrationBuilder.DropTable(
                name: "RoleAccount");

            migrationBuilder.DropTable(
                name: "ScannedReceipts");

            migrationBuilder.DropTable(
                name: "SellersLocations");

            migrationBuilder.DropTable(
                name: "SharedCartItem");

            migrationBuilder.DropTable(
                name: "SimilarProducts");

            migrationBuilder.DropTable(
                name: "SlideShow");

            migrationBuilder.DropTable(
                name: "Store");

            migrationBuilder.DropTable(
                name: "UnmatchedReceiptItems");

            migrationBuilder.DropTable(
                name: "UserAddresses");

            migrationBuilder.DropTable(
                name: "UserFridge");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "Invoice");

            migrationBuilder.DropTable(
                name: "Distributor");

            migrationBuilder.DropTable(
                name: "Ingredients");

            migrationBuilder.DropTable(
                name: "Role");

            migrationBuilder.DropTable(
                name: "FamilyGroup");

            migrationBuilder.DropTable(
                name: "Location");

            migrationBuilder.DropTable(
                name: "Seller");

            migrationBuilder.DropTable(
                name: "Address");

            migrationBuilder.DropTable(
                name: "Product");

            migrationBuilder.DropTable(
                name: "Account");

            migrationBuilder.DropTable(
                name: "IngredientsTypes");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "ProductCategory");

            migrationBuilder.DropTable(
                name: "ProductManufacturer");

            migrationBuilder.DropTable(
                name: "Packaging");

            migrationBuilder.DropTable(
                name: "ProductNames");
        }
    }
}
