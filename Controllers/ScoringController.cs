using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using CreditScoringService.Models;

namespace CreditScoringService.Controllers;

/// <summary>
/// Контроллер кредитного скоринга.
/// Выполняет оценку заёмщика, рассчитывает условия кредита и взаимодействует
/// со смежным сервисом оценки залога.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ScoringController : ControllerBase
{
    private static readonly List<CreditApplicationResponse> Applications = new();
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;

    public ScoringController(IHttpClientFactory httpClientFactory, IConfiguration config)
    {
        _httpClient = httpClientFactory.CreateClient();
        _config = config;
    }

    /// <summary>
    /// Получить список всех обработанных кредитных заявок.
    /// </summary>
    /// <param name="status">
    /// Необязательный фильтр по решению: например, <c>Approved</c>, <c>Rejected</c>,
    /// <c>ApprovedWithConditions</c>. Регистр не учитывается.
    /// </param>
    /// <returns>Список кредитных заявок с результатами скоринга.</returns>
    /// <response code="200">Список заявок успешно получен.</response>
    [HttpGet("applications")]
    [ProducesResponseType(typeof(IEnumerable<CreditApplicationResponse>), StatusCodes.Status200OK)]
    public ActionResult<IEnumerable<CreditApplicationResponse>> GetApplications([FromQuery] string? status = null)
    {
        var query = Applications.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(a => a.Decision.Equals(status, StringComparison.OrdinalIgnoreCase));

        return Ok(query);
    }

    /// <summary>
    /// Выполнить кредитный скоринг заёмщика и рассчитать условия с учётом оценки залога.
    /// </summary>
    /// <param name="req">Данные кредитной заявки: заёмщик, доход, срок, залог и ИНН.</param>
    /// <returns>Результат скоринга, решение по заявке и рассчитанные условия кредита.</returns>
    /// <response code="200">Заявка обработана. Возвращается решение: одобрено, одобрено с условиями или отклонено.</response>
    /// <response code="400">Некорректные входные данные: возраст вне диапазона 18–70 лет или неположительные суммы/срок.</response>
    /// <response code="502">Сервис оценки залога вернул пустой или некорректный ответ.</response>
    /// <response code="503">Сервис оценки залога временно недоступен.</response>
    [HttpPost("calculate")]
    [ProducesResponseType(typeof(CreditApplicationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<CreditApplicationResponse>> Calculate([FromBody] ApplicationRequest req)
    {
        // 1. Базовая валидация
        if (req.Age < 18 || req.Age > 70)
            return BadRequest(new { error = "Возраст заёмщика должен быть от 18 до 70 лет." });
        if (req.MonthlyIncome <= 0 || req.RequestedAmount <= 0 || req.TermMonths <= 0)
            return BadRequest(new { error = "Доход, сумма и срок кредита должны быть больше нуля." });

        // 2. Эмуляция запроса во внешний API БКИ по ИНН
        bool hasBadHistory = req.Inn.EndsWith("00");
        decimal existingMonthlyDebt = req.Inn.EndsWith("5") ? req.MonthlyIncome * 0.25m : 0m;
        int overdueCount = hasBadHistory ? 3 : 0;

        // Предварительный платёж по базовой ставке 16% для расчёта ПДН
        decimal preliminaryPayment = CalculateAnnuity(req.RequestedAmount, 16.0, req.TermMonths);
        double dti = Math.Round((double)((existingMonthlyDebt + preliminaryPayment) / req.MonthlyIncome) * 100.0, 2);

        // 3. Скоринговая модель (0 - 1000 баллов)
        int score = 500;
        score += req.Age is >= 25 and <= 55 ? 120 : 50;
        score += Math.Min(180, req.WorkExperienceMonths * 3);
        score += dti < 30 ? 150 : dti <= 50 ? 50 : -150;
        score -= overdueCount * 100;
        score = Math.Clamp(score, 0, 1000);

        string riskTier = score >= 750 ? "Low" : score >= 550 ? "Medium" : "High";
        decimal maxAffordablePayment = Math.Max(0m, (req.MonthlyIncome * 0.50m) - existingMonthlyDebt);

        // Проверка стоп-факторов до вызова сервиса залога
        if (dti > 55.0 || hasBadHistory)
        {
            var rejectedApp = new CreditApplicationResponse
            {
                ApplicationId = Applications.Count + 1,
                ApplicantName = req.ApplicantName,
                Decision = "Rejected",
                DecisionReason = hasBadHistory ? "Отказ по данным БКИ (критические просрочки)" : $"Превышен предельный ПДН ({dti}% > 55%)",
                ScoringPoints = score,
                RiskTier = riskTier,
                DtiRatio = dti,
                CreatedAt = DateTime.UtcNow
            };
            Applications.Add(rejectedApp);
            return Ok(rejectedApp);
        }

        // 4. Интеграция со смежным микросервисом CollateralValuationService (API 2)
        var collateralApiUrl = _config["CollateralServiceUrl"] ?? "http://localhost:5002/api/collateral/evaluate";
        CollateralValuationDto? valuation;

        try
        {
            var payload = new
            {
                req.Collateral.PropertyType,
                req.Collateral.AreaOrMileage,
                req.Collateral.YearBuilt,
                req.Collateral.District,
                ApplicantRiskTier = riskTier,
                MaxAffordablePayment = maxAffordablePayment,
                RequestedLoanAmount = req.RequestedAmount
            };

            var response = await _httpClient.PostAsJsonAsync(collateralApiUrl, payload);
            if (!response.IsSuccessStatusCode)
            {
                var errText = await response.Content.ReadAsStringAsync();
                return StatusCode((int)response.StatusCode, new { error = "Ошибка сервиса оценки залога", details = errText });
            }

            valuation = await response.Content.ReadFromJsonAsync<CollateralValuationDto>();
            if (valuation == null)
                return StatusCode(502, new { error = "Пустой ответ от сервиса оценки залога." });
        }
        catch (Exception ex)
        {
            return StatusCode(503, new { error = "Сервис оценки залога временно недоступен.", details = ex.Message });
        }

        // 5. Финальный расчёт LTV, персональной ставки и аннуитетного платежа
        double ltv = valuation.LiquidationValue > 0
            ? Math.Round((double)(req.RequestedAmount / valuation.LiquidationValue) * 100.0, 2)
            : 100.0;

        double rate = 14.0; // Базовая ставка
        if (riskTier == "Medium") rate += 2.0;
        if (riskTier == "High") rate += 4.5;
        if (ltv > 80.0) rate += 1.5; // Надбавка за высокий LTV

        decimal finalPayment = CalculateAnnuity(req.RequestedAmount, rate, req.TermMonths);
        string decision = valuation.RecommendedDownPayment > 0 ? "ApprovedWithConditions" : "Approved";
        string reason = valuation.RecommendedDownPayment > 0
            ? $"Одобрено при внесении первоначального взноса {valuation.RecommendedDownPayment:N0} руб."
            : "Заявка полностью одобрена на стандартных условиях.";

        var result = new CreditApplicationResponse
        {
            ApplicationId = Applications.Count + 1,
            ApplicantName = req.ApplicantName,
            Decision = decision,
            DecisionReason = reason,
            ScoringPoints = score,
            RiskTier = riskTier,
            DtiRatio = dti,
            LtvRatio = ltv,
            InterestRate = rate,
            MonthlyPayment = finalPayment,
            CollateralEvaluation = valuation,
            CreatedAt = DateTime.UtcNow
        };

        Applications.Add(result);
        return Ok(result);
    }

    /// <summary>
    /// Рассчитывает аннуитетный платёж по сумме, годовой ставке и сроку.
    /// </summary>
    /// <param name="amount">Сумма кредита.</param>
    /// <param name="annualRate">Годовая процентная ставка в процентах.</param>
    /// <param name="months">Срок кредита в месяцах.</param>
    /// <returns>Ежемесячный аннуитетный платёж, округлённый до двух знаков.</returns>
    private static decimal CalculateAnnuity(decimal amount, double annualRate, int months)
    {
        double monthlyRate = annualRate / 12.0 / 100.0;
        double factor = Math.Pow(1 + monthlyRate, months);
        double payment = (double)amount * (monthlyRate * factor) / (factor - 1);
        return Math.Round((decimal)payment, 2);
    }
}