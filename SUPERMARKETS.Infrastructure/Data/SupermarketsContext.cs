using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data.Models;

namespace SUPERMARKETS.Infrastructure.Data;

public partial class SupermarketsContext : DbContext
{
    public SupermarketsContext()
    {
    }

    public SupermarketsContext(DbContextOptions<SupermarketsContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Account> Accounts { get; set; }

    public virtual DbSet<ActionLog> ActionLogs { get; set; }

    public virtual DbSet<Address> Addresses { get; set; }

    public virtual DbSet<AspNetRole> AspNetRoles { get; set; }

    public virtual DbSet<AspNetRoleClaim> AspNetRoleClaims { get; set; }

    public virtual DbSet<AspNetUser> AspNetUsers { get; set; }

    public virtual DbSet<AspNetUserClaim> AspNetUserClaims { get; set; }

    public virtual DbSet<AspNetUserLogin> AspNetUserLogins { get; set; }

    public virtual DbSet<AspNetUserToken> AspNetUserTokens { get; set; }

    public virtual DbSet<CartItem> CartItems { get; set; }

    public virtual DbSet<Code> Codes { get; set; }

    public virtual DbSet<Distributor> Distributors { get; set; }

    public virtual DbSet<Gradovi> Gradovis { get; set; }

    public virtual DbSet<IdeaPrivremenaProizvodi> IdeaPrivremenaProizvodis { get; set; }

    public virtual DbSet<Ingredient> Ingredients { get; set; }

    public virtual DbSet<IngredientsType> IngredientsTypes { get; set; }

    public virtual DbSet<Invoice> Invoices { get; set; }

    public virtual DbSet<InvoiceDetail> InvoiceDetails { get; set; }

    public virtual DbSet<Location> Locations { get; set; }

    public virtual DbSet<Packaging> Packagings { get; set; }

    public virtual DbSet<PlaningNextShopping> PlaningNextShoppings { get; set; }

    public virtual DbSet<PriceChase> PriceChases { get; set; }

    public virtual DbSet<Product> Products { get; set; }

    public virtual DbSet<ProductAlcohol> ProductAlcohols { get; set; }

    public virtual DbSet<ProductAllergen> ProductAllergens { get; set; }

    public virtual DbSet<ProductCategory> ProductCategories { get; set; }

    public virtual DbSet<ProductDescription> ProductDescriptions { get; set; }

    public virtual DbSet<ProductDiscount> ProductDiscounts { get; set; }

    public virtual DbSet<ProductDistributor> ProductDistributors { get; set; }

    public virtual DbSet<ProductIngredient> ProductIngredients { get; set; }

    public virtual DbSet<ProductManufacturer> ProductManufacturers { get; set; }

    public virtual DbSet<ProductName> ProductNames { get; set; }

    public virtual DbSet<ProductNameVariant> ProductNameVariants { get; set; }

    public virtual DbSet<ProductNutritionalValue> ProductNutritionalValues { get; set; }

    public virtual DbSet<ProductPhoto> ProductPhotos { get; set; }

    public virtual DbSet<ProductSellerPriceHistory> ProductSellerPriceHistories { get; set; }

    public virtual DbSet<ProductSellerPriceHistoryForDiagram> ProductSellerPriceHistoryForDiagrams { get; set; }

    public virtual DbSet<ProductUrl> ProductUrls { get; set; }

    public virtual DbSet<ReceiptRequest> ReceiptRequests { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<RoleAccount> RoleAccounts { get; set; }

    public virtual DbSet<Seller> Sellers { get; set; }

    public virtual DbSet<SellersLocation> SellersLocations { get; set; }

    public virtual DbSet<SimilarProduct> SimilarProducts { get; set; }

    public virtual DbSet<SlideShow> SlideShows { get; set; }

    public virtual DbSet<UserAddress> UserAddresses { get; set; }

    public virtual DbSet<ViewTrazenjeProizvodaPoImenu> ViewTrazenjeProizvodaPoImenus { get; set; }

    public virtual DbSet<UserFridge> UserFridges { get; set; }

    public virtual DbSet<FridgeRecipe> FridgeRecipes { get; set; }

    public DbSet<ScannedReceipt> ScannedReceipts { get; set; }
    public DbSet<ReceiptItemMapping> ReceiptItemMappings { get; set; }
    public DbSet<UnmatchedReceiptItem> UnmatchedReceiptItems { get; set; }
    public DbSet<UserPoints> UserPoints { get; set; }
    public DbSet<UserHealthProfile> UserHealthProfiles { get; set; }

    public DbSet<StoreDirectoryView> StoreDirectory { get; set; }

    public DbSet<Store> Stores { get; set; }

    public DbSet<FamilyGroup> FamilyGroups { get; set; }
    public DbSet<FamilyMember> FamilyMembers { get; set; }
    public DbSet<SharedCartItem> SharedCartItems { get; set; }
    public DbSet<UserCartItem> UserCartItems { get; set; }
    public DbSet<UserFavorite> UserFavorites { get; set; }

    // Meal planner
    public DbSet<IngredientGroup> IngredientGroups { get; set; }
    public DbSet<Cuisine> Cuisines { get; set; }
    public DbSet<Meal> Meals { get; set; }
    public DbSet<RecipeIngredient> RecipeIngredients { get; set; }
    public DbSet<MealIngredient> MealIngredients { get; set; }
    public DbSet<RecipeIngredientSubstitute> RecipeIngredientSubstitutes { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseCollation("Latin1_General_CI_AI");

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Account");

            entity.HasIndex(e => e.Email, "IX_Account_email").IsUnique();

            entity.HasIndex(e => e.Username, "IX_Account_username").IsUnique();

            entity.Property(e => e.Address).HasMaxLength(150);
            entity.Property(e => e.City).HasMaxLength(50);
            entity.Property(e => e.Email)
                .HasMaxLength(70)
                .IsUnicode(false);
            entity.Property(e => e.FirstName).HasMaxLength(10);
            entity.Property(e => e.LastName).HasMaxLength(9);
            entity.Property(e => e.Password).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(17);
            entity.Property(e => e.Username).HasMaxLength(50);
        });

        modelBuilder.Entity<ActionLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ActionLo__3214EC07D237209A");

            entity.ToTable("ActionLog");

            entity.Property(e => e.ActionTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ActionType).HasMaxLength(50);
            entity.Property(e => e.IpAddress).HasMaxLength(50);
            entity.Property(e => e.LoginUsername).HasMaxLength(100);
            entity.Property(e => e.ReferrerUrl).HasMaxLength(2048);
            entity.Property(e => e.RequestUrl).HasMaxLength(2048);
            entity.Property(e => e.UserAgent).HasMaxLength(512);
        });

        modelBuilder.Entity<Address>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Addresse__3213E83F8A763FC4");

            entity.ToTable("Address");

            entity.Property(e => e.Address1)
                .HasMaxLength(189)
                .HasColumnName("Address");
            entity.Property(e => e.City).HasMaxLength(43);
            entity.Property(e => e.Country).HasMaxLength(43);
            entity.Property(e => e.PosatlCode).HasMaxLength(43);
        });

        modelBuilder.Entity<AspNetRole>(entity =>
        {
            entity.HasIndex(e => e.NormalizedName, "RoleNameIndex")
                .IsUnique()
                .HasFilter("([NormalizedName] IS NOT NULL)");

            entity.Property(e => e.Name).HasMaxLength(256);
            entity.Property(e => e.NormalizedName).HasMaxLength(256);
        });

        modelBuilder.Entity<AspNetRoleClaim>(entity =>
        {
            entity.HasIndex(e => e.RoleId, "IX_AspNetRoleClaims_RoleId");

            entity.HasOne(d => d.Role).WithMany(p => p.AspNetRoleClaims).HasForeignKey(d => d.RoleId);
        });

        modelBuilder.Entity<AspNetUser>(entity =>
        {
            entity.HasIndex(e => e.NormalizedEmail, "EmailIndex");

            entity.HasIndex(e => e.NormalizedUserName, "UserNameIndex")
                .IsUnique()
                .HasFilter("([NormalizedUserName] IS NOT NULL)");

            entity.Property(e => e.Address).HasMaxLength(50);
            entity.Property(e => e.City).HasMaxLength(50);
            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.FirstName).HasMaxLength(50);
            entity.Property(e => e.LastName).HasMaxLength(50);
            entity.Property(e => e.NormalizedEmail).HasMaxLength(256);
            entity.Property(e => e.NormalizedUserName).HasMaxLength(256);
            entity.Property(e => e.UserName).HasMaxLength(256);

            entity.HasMany(d => d.Roles).WithMany(p => p.Users)
                .UsingEntity<Dictionary<string, object>>(
                    "AspNetUserRole",
                    r => r.HasOne<AspNetRole>().WithMany().HasForeignKey("RoleId"),
                    l => l.HasOne<AspNetUser>().WithMany().HasForeignKey("UserId"),
                    j =>
                    {
                        j.HasKey("UserId", "RoleId");
                        j.ToTable("AspNetUserRoles");
                        j.HasIndex(new[] { "RoleId" }, "IX_AspNetUserRoles_RoleId");
                    });
        });

        modelBuilder.Entity<AspNetUserClaim>(entity =>
        {
            entity.HasIndex(e => e.UserId, "IX_AspNetUserClaims_UserId");

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserClaims).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<AspNetUserLogin>(entity =>
        {
            entity.HasKey(e => new { e.LoginProvider, e.ProviderKey });

            entity.HasIndex(e => e.UserId, "IX_AspNetUserLogins_UserId");

            entity.Property(e => e.LoginProvider).HasMaxLength(128);
            entity.Property(e => e.ProviderKey).HasMaxLength(128);

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserLogins).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<AspNetUserToken>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.LoginProvider, e.Name });

            entity.Property(e => e.LoginProvider).HasMaxLength(128);
            entity.Property(e => e.Name).HasMaxLength(128);

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserTokens).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.ToTable("CartItem");

            entity.Property(e => e.Quantity).HasColumnType("decimal(6, 2)");
            entity.Property(e => e.SellerName).HasMaxLength(20);
            entity.Property(e => e.SessionId).HasMaxLength(150);

            entity.HasOne(d => d.Product).WithMany(p => p.CartItems)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CartItem_Product");

            entity.HasOne(d => d.User).WithMany(p => p.CartItems)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_CartItem_Account");
        });

        modelBuilder.Entity<Code>(entity =>
        {
            entity.Property(e => e.Id)
                .ValueGeneratedNever()
                .HasColumnName("id");
            entity.Property(e => e.Barcode).HasMaxLength(1000);
            entity.Property(e => e.Code1)
                .HasMaxLength(200)
                .HasColumnName("code");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Qrcode)
                .HasMaxLength(1000)
                .HasColumnName("QRCode");

            entity.HasOne(d => d.Product).WithMany(p => p.Codes)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Codes_Product");
        });

        modelBuilder.Entity<Distributor>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Distribu__3214EC076569DB25");

            entity.ToTable("Distributor");

            entity.Property(e => e.Address).HasMaxLength(189);
            entity.Property(e => e.Country).HasMaxLength(43);
            entity.Property(e => e.Name).HasMaxLength(89);
        });

        modelBuilder.Entity<Gradovi>(entity =>
        {
            entity.ToTable("Gradovi");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Drzava)
                .HasMaxLength(50)
                .HasColumnName("drzava");
            entity.Property(e => e.NazivGrada)
                .HasMaxLength(50)
                .HasColumnName("nazivGrada");
        });

        modelBuilder.Entity<IdeaPrivremenaProizvodi>(entity =>
        {
            entity.ToTable("IDEA_privremena_proizvodi");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CijenaPoKomadu).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.CijenaUkupno).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.DatumUnosa)
                .HasColumnType("datetime")
                .HasColumnName("datumUnosa");
            entity.Property(e => e.Inserted).HasDefaultValue(false);
            entity.Property(e => e.Kategorija)
                .HasMaxLength(250)
                .HasColumnName("kategorija");
            entity.Property(e => e.Kolicina).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .HasColumnName("name");
            entity.Property(e => e.Opis)
                .HasMaxLength(1050)
                .HasColumnName("opis");
            entity.Property(e => e.Picture)
                .HasMaxLength(550)
                .HasColumnName("picture");
            entity.Property(e => e.Popust).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.SourceUrl).HasMaxLength(500);
            entity.Property(e => e.TimeOfInsert).HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<Ingredient>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Ingredie__3213E83F15C2297A");

            entity.Property(e => e.IngredientsDetails).HasMaxLength(1000);
            entity.Property(e => e.Name).HasMaxLength(1000);
            entity.Property(e => e.Resource)
                .HasMaxLength(43)
                .IsFixedLength();
            entity.Property(e => e.TypeId).HasColumnName("TypeID");

            entity.HasOne(d => d.Type).WithMany(p => p.Ingredients)
                .HasForeignKey(d => d.TypeId)
                .HasConstraintName("FK_Ingredients_IngredientsTypes");
        });

        modelBuilder.Entity<IngredientsType>(entity =>
        {
            entity.Property(e => e.Description).HasMaxLength(650);
            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Invoice__3213E83F21526039");

            entity.ToTable("Invoice");

            entity.Property(e => e.AccountId).HasColumnName("AccountID");
            entity.Property(e => e.Created).HasColumnType("datetime");
            entity.Property(e => e.Discount).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Name).HasMaxLength(89);
            entity.Property(e => e.Notes).HasMaxLength(189);
            entity.Property(e => e.TotalCost).HasColumnType("decimal(7, 2)");

            entity.HasOne(d => d.Account).WithMany(p => p.Invoices)
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Invoice_Account");
        });

        modelBuilder.Entity<InvoiceDetail>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__InvoiceD__3213E83F8776F8CE");

            entity.Property(e => e.InvoiceId).HasColumnName("InvoiceID");
            entity.Property(e => e.Price).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Quantity).HasColumnType("decimal(7, 2)");

            entity.HasOne(d => d.Invoice).WithMany(p => p.InvoiceDetails)
                .HasForeignKey(d => d.InvoiceId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_InvoiceDetails_Invoice");

            entity.HasOne(d => d.Product).WithMany(p => p.InvoiceDetails)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_InvoiceDetails_Product");
        });

        modelBuilder.Entity<Location>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Location__3214EC07D33CEAAD");

            entity.ToTable("Location");

            entity.Property(e => e.Address).HasMaxLength(189);
            entity.Property(e => e.City).HasMaxLength(43);
            entity.Property(e => e.Country).HasMaxLength(43);
            entity.Property(e => e.Latitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.Longitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.PostalCode).HasMaxLength(43);
            entity.Property(e => e.Region).HasMaxLength(43);
        });

        modelBuilder.Entity<Packaging>(entity =>
        {
            entity.ToTable("Packaging");

            entity.Property(e => e.TotalWeight).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.TypeOfPackaging).HasMaxLength(50);
            entity.Property(e => e.TypeOfWeight).HasMaxLength(50);
            entity.Property(e => e.Weight).HasColumnType("decimal(7, 2)");
        });

        modelBuilder.Entity<PlaningNextShopping>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__PlaningN__3213E83F575B50A7");

            entity.ToTable("PlaningNextShopping");

            entity.Property(e => e.AccountId).HasColumnName("AccountID");
            entity.Property(e => e.DateRange).HasColumnType("datetime");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");

            entity.HasOne(d => d.Account).WithMany(p => p.PlaningNextShoppings)
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlaningNextShopping_Account");

            entity.HasOne(d => d.Product).WithMany(p => p.PlaningNextShoppings)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlaningNextShopping_Product");
        });

        modelBuilder.Entity<PriceChase>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__PriceCha__3213E83FC0A0833E");

            entity.ToTable("PriceChase");

            entity.Property(e => e.AccountId).HasColumnName("AccountID");
            entity.Property(e => e.ExpectedPrice).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Price).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");

            entity.HasOne(d => d.Account).WithMany(p => p.PriceChases)
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PriceChase_Account");

            entity.HasOne(d => d.Product).WithMany(p => p.PriceChases)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PriceChase_Product");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Product");

            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.DescriptionId).HasColumnName("DescriptionID");
            entity.Property(e => e.ExpireDate).HasColumnType("datetime");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("datetime")
                .HasColumnName("insertDateTime");
            entity.Property(e => e.LoginUsername)
                .HasMaxLength(50)
                .HasColumnName("loginUsername");
            entity.Property(e => e.ManufacturerId).HasColumnName("ManufacturerID");
            entity.Property(e => e.NaMjeru).HasColumnName("naMjeru");
            entity.Property(e => e.NutritionalValuesId).HasColumnName("NutritionalValuesID");
            entity.Property(e => e.PackagingId).HasColumnName("PackagingID");
            entity.Property(e => e.PhotosId).HasColumnName("PhotosID");
            entity.Property(e => e.ProductNameId).HasColumnName("ProductNameID");
            entity.Property(e => e.IsEdible).HasDefaultValue(true);
            //entity.Property(e => e.LowestDiscountPercent).HasColumnName("LowestDiscountPercent");

            entity.HasOne(d => d.Category).WithMany(p => p.Products)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Product_Category");

            entity.HasOne(d => d.Manufacturer).WithMany(p => p.Products)
                .HasForeignKey(d => d.ManufacturerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Product_Manufacturer");

            entity.HasOne(d => d.Packaging).WithMany(p => p.Products)
                .HasForeignKey(d => d.PackagingId)
                .HasConstraintName("FK_Product_Packaging");

            entity.HasOne(d => d.ProductName).WithMany(p => p.Products)
                .HasForeignKey(d => d.ProductNameId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Product_ProductNames");
        });

        modelBuilder.Entity<ProductAlcohol>(entity =>
        {
            entity.ToTable("ProductAlcohol");

            entity.Property(e => e.AlcoholPercent).HasColumnType("decimal(7, 2)");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductAlcohols)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Alcohol_Product");
        });

        modelBuilder.Entity<ProductAllergen>(entity =>
        {
            entity.Property(e => e.Name).HasMaxLength(2050);

            entity.HasOne(d => d.Product).WithMany(p => p.ProductAllergens)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Allergens_Product");
        });

        modelBuilder.Entity<ProductCategory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Category__3213E83F870C2E3C");

            entity.ToTable("ProductCategory");

            entity.Property(e => e.Name).HasMaxLength(250);

            entity.HasOne(d => d.Parent).WithMany(p => p.InverseParent)
                .HasForeignKey(d => d.ParentId)
                .HasConstraintName("FK_Category_Category");
        });

        modelBuilder.Entity<ProductDescription>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Descript__3214EC0779DF1A59");

            entity.ToTable("ProductDescription");

            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.ShortDecription).HasMaxLength(500);

            entity.HasOne(d => d.Product).WithMany(p => p.ProductDescriptions)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductDescription_Product");
        });

        modelBuilder.Entity<ProductDiscount>(entity =>
        {
            entity.Property(e => e.DateEnd).HasColumnType("datetime");
            entity.Property(e => e.DateStart).HasColumnType("datetime");
            entity.Property(e => e.DiscountName).HasMaxLength(50);
            entity.Property(e => e.DiscountPercent).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.NewPrice).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.OldPrice).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.SellerId).HasColumnName("SellerID");
            entity.Property(e => e.TimeOfInsert).HasColumnType("datetime");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductDiscounts)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductDiscounts_Product");

            entity.HasOne(d => d.Seller).WithMany(p => p.ProductDiscounts)
                .HasForeignKey(d => d.SellerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductDiscounts_Seller");
        });

        modelBuilder.Entity<ProductDistributor>(entity =>
        {
            entity.ToTable("ProductDistributor");

            entity.Property(e => e.DistributorId).HasColumnName("DistributorID");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");

            entity.HasOne(d => d.Distributor).WithMany(p => p.ProductDistributors)
                .HasForeignKey(d => d.DistributorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductDistributor_Distributor");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductDistributors)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductDistributor_Product");
        });

        modelBuilder.Entity<ProductIngredient>(entity =>
        {
            entity.Property(e => e.IngredientsId).HasColumnName("IngredientsID");
            entity.Property(e => e.Percentage).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Weight).HasColumnType("decimal(7, 2)");

            entity.HasOne(d => d.Ingredients).WithMany(p => p.ProductIngredients)
                .HasForeignKey(d => d.IngredientsId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductIngredients_Ingredients");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductIngredients)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductIngredients_Product");
        });

        modelBuilder.Entity<ProductManufacturer>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Manufacturer");

            entity.ToTable("ProductManufacturer");

            entity.Property(e => e.Address).HasMaxLength(189);
            entity.Property(e => e.Country).HasMaxLength(43);
            entity.Property(e => e.Name).HasMaxLength(89);
        });

        modelBuilder.Entity<ProductName>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__productN__3213E83F41B68868");

            entity.Property(e => e.DisplayName).HasMaxLength(89);
            entity.Property(e => e.Name1).HasMaxLength(89);
            entity.Property(e => e.Name10).HasMaxLength(89);
            entity.Property(e => e.Name2).HasMaxLength(89);
            entity.Property(e => e.Name3).HasMaxLength(89);
            entity.Property(e => e.Name4).HasMaxLength(89);
            entity.Property(e => e.Name5).HasMaxLength(89);
            entity.Property(e => e.Name6).HasMaxLength(89);
            entity.Property(e => e.Name7).HasMaxLength(89);
            entity.Property(e => e.Name8).HasMaxLength(89);
            entity.Property(e => e.Name9).HasMaxLength(89);
        });

        modelBuilder.Entity<ProductNameVariant>(entity =>
        {
            entity.ToTable("ProductNameVariant");

            entity.Property(e => e.Variant).HasMaxLength(200);
            entity.Property(e => e.NormalizedVariant)
                .HasMaxLength(200);

            entity.HasOne(d => d.ProductName)
                .WithMany(p => p.Variants)
                .HasForeignKey(d => d.ProductNameId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_ProductNameVariant_ProductName");
        });

        modelBuilder.Entity<ProductNutritionalValue>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Nutritio__3213E83F6F892F5D");

            entity.Property(e => e.CarboHidrates).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Energy).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Fat).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Fibers).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.FromWichSugars).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Proteins).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Salt).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.SaturatedFattyAcids).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.UnSaturatedFattyAcids).HasColumnType("decimal(7, 2)");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductNutritionalValues)
                .HasForeignKey(d => d.ProductId)
                .HasConstraintName("FK_NutritionalValues_Product1");
        });

        modelBuilder.Entity<ProductPhoto>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ProductP__3214EC078B78FC05");

            entity.Property(e => e.Name).HasMaxLength(1000);
            entity.Property(e => e.ProductId).HasColumnName("ProductID");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductPhotos)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Photos_Product");
        });

        modelBuilder.Entity<ProductSellerPriceHistory>(entity =>
        {
            entity.ToTable("ProductSellerPriceHistory");

            entity.Property(e => e.InsertDateTime).HasColumnName("insertDateTime");
            entity.Property(e => e.IsActive).HasColumnName("isActive");
            entity.Property(e => e.LoginUsername)
                .HasMaxLength(50)
                .HasColumnName("loginUsername");
            entity.Property(e => e.Price).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.PromotionType).HasMaxLength(50);
            entity.Property(e => e.RegularPrice).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.SellerId).HasColumnName("SellerID");
            entity.Property(e => e.SellerReportDropPercentage).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Source).HasMaxLength(250);

            entity.HasOne(d => d.Product).WithMany(p => p.ProductSellerPriceHistories)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PriceHistory_Product");

            entity.HasOne(d => d.Seller).WithMany(p => p.ProductSellerPriceHistories)
                .HasForeignKey(d => d.SellerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PriceHistory_Seller");
        });

        modelBuilder.Entity<ProductSellerPriceHistoryForDiagram>(entity =>
        {
            entity.ToTable("ProductSellerPriceHistoryForDiagram");

            entity.Property(e => e.DateTillPriceIsValid).HasColumnType("datetime");
            entity.Property(e => e.Price).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.RegularPrice).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.SellerId).HasColumnName("SellerID");
            entity.Property(e => e.SellerReportDropPercentage).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.TimeOfInsert).HasColumnType("datetime");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductSellerPriceHistoryForDiagrams)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductSellerPriceHistoryForDiagram_Product");

            entity.HasOne(d => d.Seller).WithMany(p => p.ProductSellerPriceHistoryForDiagrams)
                .HasForeignKey(d => d.SellerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductSellerPriceHistoryForDiagram_Seller");
        });

        modelBuilder.Entity<ProductUrl>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Urls");

            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Url1)
                .HasMaxLength(350)
                .HasColumnName("url1");
            entity.Property(e => e.Url10)
                .HasMaxLength(350)
                .HasColumnName("url10");
            entity.Property(e => e.Url2)
                .HasMaxLength(350)
                .HasColumnName("url2");
            entity.Property(e => e.Url3)
                .HasMaxLength(350)
                .HasColumnName("url3");
            entity.Property(e => e.Url4)
                .HasMaxLength(350)
                .HasColumnName("url4");
            entity.Property(e => e.Url5)
                .HasMaxLength(350)
                .HasColumnName("url5");
            entity.Property(e => e.Url6)
                .HasMaxLength(350)
                .HasColumnName("url6");
            entity.Property(e => e.Url7)
                .HasMaxLength(350)
                .HasColumnName("url7");
            entity.Property(e => e.Url8)
                .HasMaxLength(350)
                .HasColumnName("url8");
            entity.Property(e => e.Url9)
                .HasMaxLength(350)
                .HasColumnName("url9");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductUrls)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Urls_Product");
        });

        modelBuilder.Entity<ReceiptRequest>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ReceiptR__3214EC071D75003B");

            entity.ToTable("ReceiptRequest");

            entity.HasIndex(e => e.Url, "IX_ReceiptRequest_Url").IsUnique();

            entity.Property(e => e.InsertedAt).HasColumnType("datetime");
            entity.Property(e => e.Ipaddress)
                .HasMaxLength(50)
                .HasColumnName("IPAddress");
            entity.Property(e => e.LastAttemptDateTime).HasColumnType("datetime");
            entity.Property(e => e.LoginUsername).HasMaxLength(150);
            entity.Property(e => e.RetryCount).HasDefaultValue(0);
            entity.Property(e => e.Url).HasMaxLength(1000);
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Role");

            entity.Property(e => e.Name)
                .HasMaxLength(250)
                .IsUnicode(false);
        });

        modelBuilder.Entity<RoleAccount>(entity =>
        {
            entity.HasKey(e => new { e.RoleId, e.AccountId });

            entity.ToTable("RoleAccount");

            entity.HasOne(d => d.Account).WithMany(p => p.RoleAccounts)
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RoleAccount_Account");

            entity.HasOne(d => d.Role).WithMany(p => p.RoleAccounts)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RoleAccount_Role");
        });

        modelBuilder.Entity<Seller>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Seller__B5FAE31E137C6720");

            entity.ToTable("Seller");

            entity.Property(e => e.Name).HasMaxLength(89);
        });

        modelBuilder.Entity<SellersLocation>(entity =>
        {
            entity.Property(e => e.LocationId).HasColumnName("LocationID");
            entity.Property(e => e.SellerId).HasColumnName("SellerID");
            entity.Property(e => e.WorkingTime)
                .HasMaxLength(10)
                .IsFixedLength();

            entity.HasOne(d => d.Location).WithMany(p => p.SellersLocations)
                .HasForeignKey(d => d.LocationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SellersLocations_Location");

            entity.HasOne(d => d.Seller).WithMany(p => p.SellersLocations)
                .HasForeignKey(d => d.SellerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SellersLocations_Seller");
        });

        modelBuilder.Entity<SimilarProduct>(entity =>
        {
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.SimilarProductId).HasColumnName("similarProductID");
            entity.Property(e => e.SimilarityOcjena)
                .HasColumnType("decimal(7, 2)")
                .HasColumnName("similarityOcjena");

            entity.HasOne(d => d.Product).WithMany(p => p.SimilarProducts)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SimilarProducts_Product");

            entity.HasOne(d => d.SimilarProductNavigation)
          .WithMany()
          .HasForeignKey(d => d.SimilarProductId)
          .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<SlideShow>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__SlideSho__3213E83F4C1E90EB");

            entity.ToTable("SlideShow");

            entity.Property(e => e.Description).HasMaxLength(189);
            entity.Property(e => e.Name).HasMaxLength(1043);
            entity.Property(e => e.Title).HasMaxLength(89);
        });

        modelBuilder.Entity<UserAddress>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__UserAddr__3213E83F4F66C5CB");

            entity.Property(e => e.AccountId).HasColumnName("AccountID");
            entity.Property(e => e.AddressId).HasColumnName("AddressID");

            entity.HasOne(d => d.Account).WithMany(p => p.UserAddresses)
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserAddresses_Account");

            entity.HasOne(d => d.Address).WithMany(p => p.UserAddresses)
                .HasForeignKey(d => d.AddressId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserAddresses_Address");
        });

        modelBuilder.Entity<ViewTrazenjeProizvodaPoImenu>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("View_TrazenjeProizvodaPoImenu");

            entity.Property(e => e.DisplayName).HasMaxLength(89);
            entity.Property(e => e.Expr1).HasMaxLength(89);
            entity.Property(e => e.Expr2).HasMaxLength(1000);
            entity.Property(e => e.Name).HasMaxLength(250);
            entity.Property(e => e.Weight).HasColumnType("decimal(7, 2)");
        });

        modelBuilder.Entity<UserFridge>(entity =>
        {
            entity.ToTable("UserFridge");
            entity.Property(e => e.AccountId).HasColumnName("AccountID").IsRequired(false);
            entity.Property(e => e.GoogleUserId).HasMaxLength(450);
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.AddedDate)
                .HasColumnType("datetime")
                .HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Quantity).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.AddedFromQr)
                .HasMaxLength(500)
                .HasColumnName("AddedFromQR");
            entity.Property(e => e.WeightType).HasMaxLength(20).IsRequired(false);

            entity.HasOne(d => d.Account)
                .WithMany()
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Product)
                .WithMany()
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<FridgeRecipe>(entity =>
        {
            entity.ToTable("FridgeRecipe");
            entity.Property(e => e.AccountId).HasColumnName("AccountID");
            entity.Property(e => e.GeneratedAt)
                .HasColumnType("datetime")
                .HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Filter).HasMaxLength(50);

            entity.HasOne(d => d.Account)
                .WithMany()
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });



        modelBuilder.Entity<StoreDirectoryView>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("vStoreDirectory");
            entity.Property(e => e.SellerLocationId).HasColumnName("SellerLocationId");
            entity.Property(e => e.SellerId).HasColumnName("SellerId");
            entity.Property(e => e.SellerName).HasColumnName("SellerName");
            entity.Property(e => e.LocationId).HasColumnName("LocationId");
            entity.Property(e => e.Address).HasColumnName("Address");
            entity.Property(e => e.City).HasColumnName("City");
            entity.Property(e => e.Longitude).HasColumnName("Longitude");
            entity.Property(e => e.Latitude).HasColumnName("Latitude");
            entity.Property(e => e.StoreId).HasColumnName("StoreId");
            entity.Property(e => e.PoslovnaJedinica).HasColumnName("PoslovnaJedinica");
            entity.Property(e => e.StoreName).HasColumnName("StoreName");
        });


        modelBuilder.Entity<Store>(entity =>
        {
            entity.ToTable("Store");

            entity.Property(e => e.SellerId).HasColumnName("SellerID");
            entity.Property(e => e.LocationId).HasColumnName("LocationID");
            entity.Property(e => e.StoreName).HasMaxLength(150);
            entity.Property(e => e.StoreType).HasMaxLength(50);
            entity.Property(e => e.ExternalSource).HasMaxLength(100);
            entity.Property(e => e.ExternalStoreCode).HasMaxLength(100);
            entity.Property(e => e.WorkingTime).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.PoslovnaJedinica).HasMaxLength(50);

            entity.HasOne(d => d.Seller)
                .WithMany()
                .HasForeignKey(d => d.SellerId)
                .HasConstraintName("FK_Store_Seller");

            entity.HasOne(d => d.Location)
                .WithMany()
                .HasForeignKey(d => d.LocationId)
                .IsRequired(false)  // ← dodaj ovo
                .HasConstraintName("FK_Store_Location");
        });


        // ── FamilyGroup ──────────────────────────────────────────────────────
        modelBuilder.Entity<FamilyGroup>(e =>
        {
            e.ToTable("FamilyGroup");
            e.HasKey(x => x.Id);

            e.Property(x => x.Name).HasMaxLength(50).IsRequired();
            e.Property(x => x.OwnerId).HasMaxLength(450).IsRequired();
            e.Property(x => x.InviteCode).HasMaxLength(12).IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            e.Property(x => x.IsActive).HasDefaultValue(true);

            e.HasIndex(x => x.InviteCode).IsUnique();
        });

        // ── FamilyMember ─────────────────────────────────────────────────────
        modelBuilder.Entity<FamilyMember>(e =>
        {
            e.ToTable("FamilyMember");
            e.HasKey(x => x.Id);

            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Nickname).HasMaxLength(30);
            e.Property(x => x.Role).HasMaxLength(10).HasDefaultValue("member");
            e.Property(x => x.JoinedAt).HasDefaultValueSql("GETDATE()");

            // Jedan korisnik — jedna grupa
            e.HasIndex(x => x.UserId).IsUnique();

            e.HasOne(x => x.FamilyGroup)
             .WithMany(g => g.Members)
             .HasForeignKey(x => x.FamilyGroupId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── SharedCartItem ───────────────────────────────────────────────────
        modelBuilder.Entity<SharedCartItem>(e =>
        {
            e.ToTable("SharedCartItem");
            e.HasKey(x => x.Id);

            e.Property(x => x.AddedByUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Quantity).HasColumnType("decimal(6,2)").HasDefaultValue(1m);
            e.Property(x => x.AddedAt).HasDefaultValueSql("GETDATE()");
            e.Property(x => x.Note).HasMaxLength(100);

            e.HasOne(x => x.FamilyGroup)
             .WithMany(g => g.CartItems)
             .HasForeignKey(x => x.FamilyGroupId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Product)
             .WithMany()
             .HasForeignKey(x => x.ProductId)
             .OnDelete(DeleteBehavior.Restrict);

        });

        // ── UserCartItem ──────────────────────────────────────────────────────
        modelBuilder.Entity<UserCartItem>(e =>
        {
            e.ToTable("UserCartItem");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.UserId, x.ProductId }).IsUnique();
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.ProductName).HasMaxLength(300).IsRequired();
            e.Property(x => x.Quantity).HasColumnType("decimal(10,3)");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("GETDATE()");

            e.HasOne(x => x.Product)
             .WithMany()
             .HasForeignKey(x => x.ProductId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Meal Planner ─────────────────────────────────────────────────────────

        modelBuilder.Entity<Cuisine>(e =>
        {
            e.ToTable("Cuisine");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.CuisineKey).HasMaxLength(50).IsRequired();
            e.HasIndex(x => x.CuisineKey).IsUnique();
        });

        modelBuilder.Entity<Meal>(e =>
        {
            e.ToTable("Meal");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.MealType).HasMaxLength(30).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.ImagePath).HasMaxLength(300);

            e.HasOne(x => x.Cuisine)
             .WithMany(c => c.Meals)
             .HasForeignKey(x => x.CuisineId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RecipeIngredient>(e =>
        {
            e.ToTable("RecipeIngredient");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.Unit).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<MealIngredient>(e =>
        {
            e.ToTable("MealIngredient");
            e.HasKey(x => x.Id);
            e.Property(x => x.Amount).HasColumnType("decimal(8,2)");

            e.HasOne(x => x.Meal)
             .WithMany(m => m.MealIngredients)
             .HasForeignKey(x => x.MealId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.RecipeIngredient)
             .WithMany(i => i.MealIngredients)
             .HasForeignKey(x => x.RecipeIngredientId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RecipeIngredientSubstitute>(e =>
        {
            e.ToTable("RecipeIngredientSubstitute");
            e.HasKey(x => x.Id);
            e.Property(x => x.Note).HasMaxLength(300);

            e.HasOne(x => x.Ingredient)
             .WithMany(i => i.Substitutes)
             .HasForeignKey(x => x.IngredientId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.SubstituteIngredient)
             .WithMany()
             .HasForeignKey(x => x.SubstituteIngredientId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
