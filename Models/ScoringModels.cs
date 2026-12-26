namespace CreditScoringService.Models;

/// <summary>
/// Параметры залогового имущества, передаваемые в сервис оценки залога.
/// </summary>
public class CollateralInput
{
    /// <summary>
    /// Тип залога: например, <c>Apartment</c>, <c>House</c>, <c>Car</c>.
    /// По умолчанию — <c>Apartment</c>.
    /// </summary>
    public string PropertyType { get; set; } = "Apartment";

    /// <summary>
    /// Площадь (кв. м) для недвижимости или пробег (км) для автомобиля.
    /// </summary>
    public double AreaOrMileage { get; set; }

    /// <summary>
    /// Год постройки объекта недвижимости (для автомобиля может быть год выпуска).
    /// </summary>
    public int YearBuilt { get; set; }

    /// <summary>
    /// Район расположения объекта: например, <c>Center</c>, <c>North</c>.
    /// По умолчанию — <c>Center</c>.
    /// </summary>
    public string District { get; set; } = "Center";
}

/// <summary>
/// Запрос на расчёт кредитного скоринга и условий кредита.
/// </summary>
public class ApplicationRequest
{
    /// <summary>
    /// ФИО заёмщика.
    /// </summary>
    public string ApplicantName { get; set; } = string.Empty;

    /// <summary>
    /// ИНН заёмщика. Используется для эмуляции запроса в БКИ:
    /// окончание <c>00</c> — критическая кредитная история,
    /// окончание <c>5</c> — наличие текущей долговой нагрузки.
    /// </summary>
    public string Inn { get; set; } = string.Empty;

    /// <summary>
    /// Возраст заёмщика. Допустимый диапазон — от 18 до 70 лет.
    /// </summary>
    public int Age { get; set; }

    /// <summary>
    /// Стаж работы в месяцах. Влияет на скоринговый балл.
    /// </summary>
    public int WorkExperienceMonths { get; set; }

    /// <summary>
    /// Ежемесячный доход заёмщика. Должен быть больше нуля.
    /// </summary>
    public decimal MonthlyIncome { get; set; }

    /// <summary>
    /// Запрашиваемая сумма кредита. Должна быть больше нуля.
    /// </summary>
    public decimal RequestedAmount { get; set; }

    /// <summary>
    /// Срок кредита в месяцах. Должен быть больше нуля.
    /// </summary>
    public int TermMonths { get; set; }

    /// <summary>
    /// Параметры залогового имущества.
    /// </summary>
    public CollateralInput Collateral { get; set; } = new();
}

/// <summary>
/// Результат оценки залога, полученный от смежного сервиса CollateralValuationService.
/// </summary>
public class CollateralValuationDto
{
    /// <summary>
    /// Рыночная стоимость залога, руб.
    /// </summary>
    public decimal MarketValue { get; set; }

    /// <summary>
    /// Применённая скидка на ликвидность, %.
    /// </summary>
    public double AppliedDiscountPercent { get; set; }

    /// <summary>
    /// Ликвидационная стоимость залога, руб.
    /// </summary>
    public decimal LiquidationValue { get; set; }

    /// <summary>
    /// Рекомендуемый первоначальный взнос, руб.
    /// Если больше нуля — заявка одобряется с условием внесения взноса.
    /// </summary>
    public decimal RecommendedDownPayment { get; set; }

    /// <summary>
    /// Категория ликвидности залога: например, <c>High</c>, <c>Medium</c>, <c>Low</c>.
    /// </summary>
    public string LiquidityCategory { get; set; } = string.Empty;
}

/// <summary>
/// Результат обработки кредитной заявки: решение, скоринг и рассчитанные условия.
/// </summary>
public class CreditApplicationResponse
{
    /// <summary>
    /// Идентификатор заявки (порядковый номер в хранилище).
    /// </summary>
    public int ApplicationId { get; set; }

    /// <summary>
    /// ФИО заёмщика.
    /// </summary>
    public string ApplicantName { get; set; } = string.Empty;

    /// <summary>
    /// Решение по заявке: <c>Approved</c>, <c>ApprovedWithConditions</c> или <c>Rejected</c>.
    /// </summary>
    public string Decision { get; set; } = string.Empty;

    /// <summary>
    /// Текстовое пояснение принятого решения.
    /// </summary>
    public string DecisionReason { get; set; } = string.Empty;

    /// <summary>
    /// Скоринговый балл заёмщика в диапазоне от 0 до 1000.
    /// </summary>
    public int ScoringPoints { get; set; }

    /// <summary>
    /// Категория риска: <c>Low</c> (≥ 750), <c>Medium</c> (550–749) или <c>High</c> (&lt; 550).
    /// </summary>
    public string RiskTier { get; set; } = string.Empty;

    /// <summary>
    /// Показатель долговой нагрузки (Debt-to-Income), %.
    /// </summary>
    public double DtiRatio { get; set; }

    /// <summary>
    /// Отношение суммы кредита к ликвидационной стоимости залога (Loan-to-Value), %.
    /// </summary>
    public double LtvRatio { get; set; }

    /// <summary>
    /// Персональная процентная ставка по кредиту, % годовых.
    /// </summary>
    public double InterestRate { get; set; }

    /// <summary>
    /// Рассчитанный ежемесячный аннуитетный платёж, руб.
    /// </summary>
    public decimal MonthlyPayment { get; set; }

    /// <summary>
    /// Результат оценки залога. Может отсутствовать, если заявка отклонена до обращения к сервису залога.
    /// </summary>
    public CollateralValuationDto? CollateralEvaluation { get; set; }

    /// <summary>
    /// Дата и время создания заявки (UTC).
    /// </summary>
    public DateTime CreatedAt { get; set; }
}