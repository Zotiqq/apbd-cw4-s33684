namespace LegacyRenewalApp;

public class BillingService : IBillingService
{
    public void Process(RenewalInvoice invoice, Customer customer)
    {
        LegacyBillingGateway.SaveInvoice(invoice);

        if (customer.Email != "")
        {
            string subject = "Subscription renewal invoice";
            string body = "Hello " + customer.FullName + ", your renewal for plan " + invoice.PlanCode + 
                          " has been prepared. Final amount: " + invoice.FinalAmount + ".";
                
            LegacyBillingGateway.SendEmail(customer.Email, subject, body);
        }
    }
}