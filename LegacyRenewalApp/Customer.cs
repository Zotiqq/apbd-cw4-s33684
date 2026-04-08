namespace LegacyRenewalApp
{
    public class Customer
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Segment { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public int YearsWithCompany { get; set; }
        public int LoyaltyPoints { get; set; }
        public bool IsActive { get; set; }
        
        public decimal GetTaxRate()
        {
            if (Country == "Poland") return 0.23m;
            if (Country == "Germany") return 0.19m;
            if (Country == "Czech Republic") return 0.21m;
            if (Country == "Norway") return 0.25m;
            
            return 0.20m;
        }

        public decimal GetSegmentDiscountRate()
        {
            if (Segment == "Silver") return 0.05m;
            if (Segment == "Gold") return 0.10m;
            if (Segment == "Platinum") return 0.15m;
            
            return 0m;
        }

        public decimal GetLoyaltyDiscountRate()
        {
            if (YearsWithCompany >= 5) return 0.07m;
            if (YearsWithCompany >= 2) return 0.03m;
            
            return 0m;
        }
    }
    
}
