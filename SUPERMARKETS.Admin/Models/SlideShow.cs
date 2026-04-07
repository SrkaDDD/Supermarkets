using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Admin.Models;

public partial class SlideShow
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public bool Status { get; set; }

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;
}
