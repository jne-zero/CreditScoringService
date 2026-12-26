namespace CreditScoringService.Models;

public class CollateralInput
{
    public string PropertyType { get; set; } = "Apartment";
    public double AreaOrMileage { get; set; }
    public int YearBuilt { get; set; }
    public string District { get; set; } = "Center";
}

public class ApplicationRequest
{
    public string ApplicantName { get; set; } = string.Empty;
    public string Inn { get; set; } = string.Empty;
    public int Age { get; set; }
    public int WorkExperienceMonths { get; set; }
    public decimal MonthlyIncome { get; set; }
    public decimal RequestedAmount { get; set; }
    public int TermMonths { get; set; }
    public CollateralInput Collateral { get; set; } = new();
}

public class CollateralValuationDto
{
    public decimal MarketValue { get; set; }
    public double AppliedDiscountPercent { get; set; }
    public decimal LiquidationValue { get; set; }
    public decimal RecommendedDownPayment { get; set; }
    public string LiquidityCategory { get; set; } = string.Empty;
}

public class CreditApplicationResponse
{
    public int ApplicationId { get; set; }
    public string ApplicantName { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string DecisionReason { get; set; } = string.Empty;
    public int ScoringPoints { get; set; }
    public string RiskTier { get; set; } = string.Empty;
    public double DtiRatio { get; set; }
    public double LtvRatio { get; set; }
    public double InterestRate { get; set; }
    public decimal MonthlyPayment { get; set; }
    public CollateralValuationDto? CollateralEvaluation { get; set; }
    public DateTime CreatedAt { get; set; }
}
