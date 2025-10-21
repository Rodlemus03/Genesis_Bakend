namespace CazuelaChapina.Api.Services;

public class PricingService
{
    public (decimal unit, decimal halfDozen, decimal dozen) TamalPrices(decimal basePrice)
        => (basePrice, Math.Round(basePrice*6m*0.95m,2), Math.Round(basePrice*12m*0.90m,2));
}
