using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class UserAddress
{
    public int Id { get; set; }

    public int AccountId { get; set; }

    public int AddressId { get; set; }

    public virtual Account Account { get; set; } = null!;

    public virtual Address Address { get; set; } = null!;
}
