using AltheaStore.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AltheaStore.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, IConfiguration config)
    {
        if (!await db.AdminUsers.AnyAsync())
        {
            var username = config["Admin:Username"] ?? "admin";
            var password = config["Admin:Password"] ?? "Admin1234!";
            var admin = new AdminUser { Username = username };
            admin.PasswordHash = new PasswordHasher<AdminUser>().HashPassword(admin, password);
            db.AdminUsers.Add(admin);
        }

        if (!await db.Products.AnyAsync())
        {
            db.Products.AddRange(BuildProducts());
        }
        else
        {
            // Align the original Lash Boost Serum seed with the Lash & Brow Serum product on existing databases.
            var legacyLash = await db.Products.FirstOrDefaultAsync(p =>
                p.Slug == "lash-boost-serum" && p.Name == "Lash Boost Serum");
            if (legacyLash is not null)
            {
                ApplyLashProduct(legacyLash, legacyLash.CreatedAt);
            }
        }

        await db.SaveChangesAsync();
    }

    private static Product LashProduct()
    {
        var product = new Product();
        ApplyLashProduct(product, DateTime.UtcNow.AddDays(-1));
        return product;
    }

    private static void ApplyLashProduct(Product p, DateTime createdAt)
    {
        p.Name = "Lash & Brow Serum Special Edition";
        p.Slug = "lash-brow-serum-special-edition";
        p.Category = "Eye Care";
        p.Price = 45.00m;
        p.CompareAtPrice = null;
        p.ImageUrl = "/images/products/lash-brow-serum.jpg";
        p.Rating = 5.0;
        p.ReviewCount = 9;
        p.Badge = "Best Seller";
        p.Stock = 60;
        p.IsBestSeller = true;
        p.CreatedAt = createdAt;
        p.ShortDescription = "A lightweight, science-backed serum that nourishes lashes and brows for a fuller, denser, healthier-looking appearance.";
        p.Description =
            "Lash & Brow Serum Special Edition is a lightweight, science-backed formula designed to support healthier, stronger-looking lashes and brows over time.\n\n" +
            "Formulated with a targeted blend of peptides, botanical extracts and conditioning actives, it helps nourish hair follicles, strengthen existing hairs and reduce the look of breakage — without irritation or heaviness. The peptide complex includes Biotinoyl Tripeptide-1, Myristoyl Hexapeptide-16 and Myristoyl Pentapeptide-17, supported by niacinamide, panthenol, biotin and a botanical blend of rosemary, chamomile, horsetail, sage, nettle, lemon balm and hops extracts.\n\n" +
            "With consistent use, lashes and brows appear fuller, denser and more defined while maintaining a natural look. In 28 days you'll notice fuller-looking lashes and brows, improved strength and resilience, reduced breakage and fallout, and a healthier overall appearance.";
    }

    private static Product P(
        string name, string slug, string category, decimal price, decimal? compare,
        string image, double rating, int reviews, string? badge, int stock, int daysAgo,
        string shortDescription, string description) => new()
        {
            Name = name,
            Slug = slug,
            Category = category,
            Price = price,
            CompareAtPrice = compare,
            ImageUrl = $"/images/products/{image}",
            Rating = rating,
            ReviewCount = reviews,
            Badge = badge,
            Stock = stock,
            IsBestSeller = true,
            CreatedAt = DateTime.UtcNow.AddDays(-daysAgo),
            ShortDescription = shortDescription,
            Description = description
        };

    private static List<Product> BuildProducts() => new()
    {
        P("Relief Cream 345", "relief-cream-345", "Cream", 22.95m, 27.00m,
            "relief-cream-345.jpg", 4.8, 916, null, 120, 40,
            "A barrier-repair cream with ceramides, PDRN and niacinamide for calm, resilient skin.",
            "The cult-favourite 345 Relief Cream pairs five ceramides with PDRN, niacinamide and panthenol to reinforce the skin barrier and soften the look of redness. Its cushiony, non-greasy texture absorbs quickly, making it comfortable for morning and night."),

        P("147 Barrier Cream", "147-barrier-cream", "Cream", 22.95m, 27.00m,
            "147-barrier-cream.jpg", 4.8, 403, "Sold out", 0, 55,
            "A rich ceramide cream for dry, reactive skin that needs extra comfort.",
            "147 Barrier Cream is a dense but fast-melting moisturiser built around ceramides, squalane and madecassoside. It seals in hydration, helps reduce tightness and leaves a soft, protected finish."),

        P("Relief Cream Mist", "relief-cream-mist", "Mist", 16.92m, 19.90m,
            "relief-cream-mist.jpg", 4.9, 223, null, 90, 48,
            "A fine, hydrating mist that refreshes makeup-free or over makeup.",
            "A weightless mist with panthenol, allantoin and green tea water. Use it to prep skin before serum, to refresh during the day, or to set makeup with a dewy finish."),

        P("Hypochlorous Rescue Mist", "hypochlorous-rescue-mist", "Mist", 16.92m, 19.90m,
            "hypochlorous-rescue-mist.jpg", 4.7, 39, "New", 75, 5,
            "A gentle hypochlorous mist for blemish-prone, easily irritated skin.",
            "Hypochlorous acid helps calm the look of irritation while supporting the skin's natural balance. A fine, non-sticky mist for post-workout skin, maskne and midday refresh."),

        LashProduct(),

        P("Vitamin C Boosting Serum", "vitamin-c-boosting-serum", "Serum", 20.32m, 23.90m,
            "vitamin-c-boosting-serum.jpg", 4.8, 406, null, 85, 60,
            "A brightening vitamin C serum that layers beautifully under sunscreen.",
            "A stable vitamin C blend with niacinamide and hyaluronic acid to even the look of tone and boost radiance. Lightweight, fast-absorbing and gentle enough for daily use."),

        P("Daily Gel Cleanser", "daily-gel-cleanser", "Cleanser", 12.67m, 14.90m,
            "daily-gel-cleanser.jpg", 5.0, 1, "New", 110, 2,
            "A low-pH gel cleanser that removes the day without stripping.",
            "A clear, low-pH gel that lifts sunscreen, oil and impurities while keeping skin comfortable. Rinses clean with no tight, squeaky feeling."),

        P("Green Tea Calming Sunscreen", "green-tea-calming-sunscreen", "Sunscreen", 16.92m, 19.90m,
            "green-tea-calming-sunscreen.jpg", 4.6, 19, "New", 95, 3,
            "A lightweight SPF 50+ sunscreen with green tea and no white cast.",
            "A silky daily sunscreen with broad-spectrum SPF 50+ PA++++. Green tea extract and panthenol keep skin calm while the invisible finish sits well under makeup."),

        P("Pure Grinding Cleansing Balm", "pure-grinding-cleansing-balm", "Cleanser", 19.47m, 22.90m,
            "pure-grinding-cleansing-balm.jpg", 4.8, 259, null, 70, 70,
            "A grinding balm that melts into an oil cleanser for a deep first cleanse.",
            "Twist to grind a fresh portion of balm, then massage into dry skin to dissolve sunscreen and makeup. Emulsifies with water into a silky milk and leaves no residue."),

        P("Melaclear Cream", "melaclear-cream", "Cream", 24.65m, 29.00m,
            "melaclear-cream.jpg", 4.5, 70, null, 65, 75,
            "A tone-evening cream with tranexamic acid and niacinamide.",
            "Melaclear Cream targets the look of dark spots and uneven tone with tranexamic acid, niacinamide and vitamin C derivatives. The gel-cream texture hydrates without heaviness."),

        P("PDRN Reju 5000 Cream", "pdrn-reju-5000-cream", "Cream", 24.65m, 29.00m,
            "pdrn-reju-5000-cream.jpg", 4.8, 121, null, 80, 80,
            "A firming cream with 5000 ppm PDRN for a bouncier complexion.",
            "A rich yet smooth cream with PDRN, peptides and ceramides to support elasticity and deep hydration. Skin looks plumper and more rested with regular use."),

        P("Relief Spot Powder", "relief-spot-powder", "Treatment", 13.52m, 15.90m,
            "relief-spot-powder.jpg", 5.0, 1, "New", 100, 4,
            "A targeted powder that dries down on blemishes without drying the face.",
            "A fine spot treatment powder with zinc and soothing botanicals. Dab onto areas of concern after moisturiser to help reduce the look of redness and shine."),

        P("Calming Essential Duo", "calming-essential-duo", "Sets", 37.52m, 46.90m,
            "calming-essential-duo.jpg", 4.9, 12, "New", 45, 90,
            "Two calming essentials for sensitive, easily flushed skin.",
            "A two-step set pairing the 345 Relief Cream with the Relief Cream Mist. Together they cleanse the look of stress and leave skin soft, calm and hydrated."),

        P("Eye Essential Duo", "eye-essential-duo", "Sets", 26.96m, 33.70m,
            "eye-essential-duo.jpg", 4.8, 8, "New", 40, 95,
            "A lash serum and eye cream duo for a rested, wide-awake look.",
            "The Eye Essential Duo combines the Lash & Brow Serum Special Edition with a nourishing eye cream. Peptides and panthenol condition lashes while the cream softens the look of fine lines."),

        P("Relief Cream & Mist Duo", "relief-cream-mist-duo", "Sets", 37.52m, 46.90m,
            "relief-cream-mist-duo.jpg", 4.9, 64, null, 50, 100,
            "The full 345 routine: cream and mist, together at a better price.",
            "Our bestselling cream paired with its mist counterpart. Mist first for a layer of hydration, then seal it in with the cream for a calm, glassy finish."),

        P("Dual Cream Set", "dual-cream-set", "Sets", 43.20m, 54.00m,
            "dual-cream-set.png", 4.9, 31, "Sold out", 0, 105,
            "345 Relief Cream and 147 Barrier Cream in one set.",
            "Two textures, one routine. Use 147 as a richer night cream and 345 as a lighter day cream, or layer them wherever skin feels tight."),

        P("3-Step Acne Care Set", "3-step-acne-care-set", "Sets", 56.64m, 70.80m,
            "3-step-acne-care-set.jpg", 4.7, 22, null, 35, 110,
            "Cleanse, treat and protect with a complete blemish-focused routine.",
            "A three-step set with the Daily Gel Cleanser, Relief Spot Powder and Green Tea Calming Sunscreen. A simple, gentle routine for skin prone to breakouts."),

        P("Full Product Set 345", "full-product-set-345", "Sets", 103.36m, 129.20m,
            "full-product-set-345.png", 5.0, 9, "New", 25, 85,
            "The complete 345 collection for a full barrier-first routine.",
            "Everything you need to build a complete routine: cleanser, mist, serum, cream and sunscreen. Save over 20% compared with buying each product separately."),

        P("Glowing Skincare Routine Set", "glowing-skincare-routine-set", "Sets", 108.48m, 135.60m,
            "glowing-skincare-routine-set.jpg", 4.9, 17, "Sold out", 0, 115,
            "A radiance-focused routine for dull, tired-looking skin.",
            "A curated set of brightening and hydrating favourites designed to bring back glow. Includes a cleanser, vitamin C serum, cream and sunscreen.")
    };
}
