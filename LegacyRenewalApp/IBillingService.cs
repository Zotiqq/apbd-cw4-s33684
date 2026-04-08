namespace LegacyRenewalApp;

public interface IBillingService
{
    void Process(RenewalInvoice invoice, Customer customer);
}