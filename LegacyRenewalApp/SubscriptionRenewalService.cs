using System;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        CustomerRepository customerRepo;
        SubscriptionPlanRepository planRepo;
        IBillingService billing;

        public SubscriptionRenewalService()
        {
            customerRepo = new CustomerRepository();
            planRepo = new SubscriptionPlanRepository();
            billing = new BillingService();
        }

        public SubscriptionRenewalService(CustomerRepository cr, SubscriptionPlanRepository pr, IBillingService bs)
        {
            customerRepo = cr;
            planRepo = pr;
            billing = bs;
        }

        public RenewalInvoice CreateRenewalInvoice(int customerId, string planCode, int seatCount, string paymentMethod, bool includePremiumSupport, bool useLoyaltyPoints)
        {
            if (customerId <= 0) throw new ArgumentException("Customer id must be positive");
            if (string.IsNullOrWhiteSpace(planCode)) throw new ArgumentException("Plan code is required");
            if (seatCount <= 0) throw new ArgumentException("Seat count must be positive");
            if (string.IsNullOrWhiteSpace(paymentMethod)) throw new ArgumentException("Payment method is required");

            Customer customer = customerRepo.GetById(customerId);
            SubscriptionPlan plan = planRepo.GetByCode(planCode.Trim().ToUpperInvariant());

            if (customer.IsActive == false)
            {
                throw new InvalidOperationException("Inactive customers cannot renew subscriptions");
            }

            decimal baseAmount = plan.CalculateBaseAmount(seatCount);
            
            string notes = "";
            decimal discountAmount = CalculateDiscounts(customer, plan, seatCount, baseAmount, useLoyaltyPoints, ref notes);

            decimal subtotal = baseAmount - discountAmount;
            if (subtotal < 300m)
            {
                subtotal = 300m;
                notes = notes + "minimum discounted subtotal applied; ";
            }

            decimal supportFee = plan.GetSupportFee(includePremiumSupport);
            if (includePremiumSupport)
            {
                notes = notes + "premium support included; ";
            }

            decimal paymentFee = CalculatePaymentFee(paymentMethod, subtotal + supportFee, ref notes);

            decimal taxRate = customer.GetTaxRate();
            decimal taxAmount = (subtotal + supportFee + paymentFee) * taxRate;
            
            decimal finalAmount = subtotal + supportFee + paymentFee + taxAmount;
            if (finalAmount < 500m)
            {
                finalAmount = 500m;
                notes = notes + "minimum invoice amount applied; ";
            }

            RenewalInvoice invoice = new RenewalInvoice
            {
                InvoiceNumber = "INV-" + customer.Id + "-" + plan.Code,
                CustomerName = customer.FullName,
                PlanCode = plan.Code,
                PaymentMethod = paymentMethod.ToUpper(),
                SeatCount = seatCount,
                BaseAmount = Math.Round(baseAmount, 2),
                DiscountAmount = Math.Round(discountAmount, 2),
                SupportFee = Math.Round(supportFee, 2),
                PaymentFee = Math.Round(paymentFee, 2),
                TaxAmount = Math.Round(taxAmount, 2),
                FinalAmount = Math.Round(finalAmount, 2),
                Notes = notes.Trim(),
                GeneratedAt = DateTime.Now
            };

            billing.Process(invoice, customer);

            return invoice;
        }

        private decimal CalculateDiscounts(Customer c, SubscriptionPlan p, int seats, decimal baseAmt, bool usePoints, ref string notes)
        {
            decimal total = 0m;

            decimal segmentRate = c.GetSegmentDiscountRate();
            if (segmentRate > 0)
            {
                total = total + (baseAmt * segmentRate);
                notes = notes + c.Segment.ToLower() + " discount; ";
            }
            else if (c.Segment == "Education" && p.IsEducationEligible)
            {
                total = total + (baseAmt * 0.20m);
                notes = notes + "education discount; ";
            }

            decimal loyaltyRate = c.GetLoyaltyDiscountRate();
            if (loyaltyRate > 0)
            {
                total = total + (baseAmt * loyaltyRate);
                if (c.YearsWithCompany >= 5) notes = notes + "long-term loyalty discount; ";
                else notes = notes + "basic loyalty discount; ";
            }

            if (seats >= 50) { total = total + (baseAmt * 0.12m); notes = notes + "large team discount; "; }
            else if (seats >= 20) { total = total + (baseAmt * 0.08m); notes = notes + "medium team discount; "; }
            else if (seats >= 10) { total = total + (baseAmt * 0.04m); notes = notes + "small team discount; "; }

            if (usePoints && c.LoyaltyPoints > 0)
            {
                int pts = c.LoyaltyPoints;
                if (pts > 200) pts = 200;
                total = total + pts;
                notes = notes + "loyalty points used; ";
            }

            return total;
        }

        private decimal CalculatePaymentFee(string method, decimal currentTotal, ref string notes)
        {
            decimal rate = 0m;
            string m = method.ToUpper();

            if (m == "CARD") { rate = 0.02m; notes = notes + "card payment fee; "; }
            else if (m == "BANK_TRANSFER") { rate = 0.01m; notes = notes + "bank transfer fee; "; }
            else if (m == "PAYPAL") { rate = 0.035m; notes = notes + "paypal fee; "; }
            else if (m == "INVOICE") { notes = notes + "invoice payment; "; }
            else throw new ArgumentException("Unsupported payment method");

            return currentTotal * rate;
        }
    }
}