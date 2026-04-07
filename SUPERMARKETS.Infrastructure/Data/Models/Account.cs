using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class Account
{
    public int Id { get; set; }

    public string Username { get; set; } = null!;

    public string Password { get; set; } = null!;

    public string FirstName { get; set; } = null!;

    public string LastName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public bool? Status { get; set; }

    public string? Phone { get; set; }

    public string City { get; set; } = null!;

    public string Address { get; set; } = null!;

    public string? PostalCode { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public bool EmailConfirmed { get; set; } = true;

    public string? EmailVerificationToken { get; set; }

    public DateTime? EmailVerificationTokenExpiry { get; set; }

    public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    public virtual ICollection<PlaningNextShopping> PlaningNextShoppings { get; set; } = new List<PlaningNextShopping>();

    public virtual ICollection<PriceChase> PriceChases { get; set; } = new List<PriceChase>();

    public virtual ICollection<RoleAccount> RoleAccounts { get; set; } = new List<RoleAccount>();

    public virtual ICollection<UserAddress> UserAddresses { get; set; } = new List<UserAddress>();
}
