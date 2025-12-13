using Skender.Stock.Indicators;
using System.Linq;
using System.Collections.Generic;
using System;
using System.Globalization;
using Domain.Models;

namespace Service;

public partial class TaService
{
    private readonly CryptoCurrenciesService _cryptoCurrenciesService;

    public TaService(CryptoCurrenciesService cryptoCurrenciesService)
    {
        _cryptoCurrenciesService = cryptoCurrenciesService;
    }

    private IEnumerable<Quote> MapToQuotes(List<Cryptocurrencyprice> prices)
    {
        return prices.OrderBy(p => p.Timestamp)
            .Select(p => new Quote
            {
                Date = p.Timestamp,
                Open = p.Open ?? p.Close ?? 0m,
                High = p.High ?? p.Close ?? 0m,
                Low = p.Low ?? p.Close ?? 0m,
                Close = p.Close ?? 0m,
                Volume = p.Volume ?? 0m
            });
    }

    public async Task<TechnicalAnalysisResult> PerformTechnicalAnalysis(int cryptoId)
    {
        var dailyData = await _cryptoCurrenciesService.GetHistoricalPricesAsync(cryptoId, 250);
        var weeklyData = await _cryptoCurrenciesService.GetHistoricalPricesAsync(cryptoId, 450);
        var monthlyData = await _cryptoCurrenciesService.GetHistoricalPricesAsync(cryptoId, 900);

        var dailyQuotes = MapToQuotes(dailyData);
        var weeklyQuotes = AggregateToWeekly(MapToQuotes(weeklyData));
        var monthlyQuotes = AggregateToMonthly(MapToQuotes(monthlyData));
        
        var dailyAnalysis = AnalyzeTimeframe(dailyQuotes, "1D");
        var weeklyAnalysis = AnalyzeTimeframe(weeklyQuotes, "1W");
        var monthlyAnalysis = AnalyzeTimeframe(monthlyQuotes, "1M");
        
        string overallDecision = DetermineOverallDecision(
            dailyAnalysis.TimeframeDecision, 
            weeklyAnalysis.TimeframeDecision, 
            monthlyAnalysis.TimeframeDecision
        );

        return new TechnicalAnalysisResult
        {
            Symbol = dailyData.FirstOrDefault()?.Cryptocurrency?.Symbol ?? "N/A",
            OverallDecision = overallDecision,
            DailyAnalysis = dailyAnalysis,
            WeeklyAnalysis = weeklyAnalysis,
            MonthlyAnalysis = monthlyAnalysis
        };
    }
    
    private IEnumerable<Quote> AggregateToWeekly(IEnumerable<Quote> dailyQuotes)
    {
        return dailyQuotes
            .GroupBy(q => CultureInfo.CurrentCulture.Calendar.GetWeekOfYear(
                q.Date, CalendarWeekRule.FirstDay, DayOfWeek.Monday))
            .Select(g => new Quote
            {
                Date = g.Last().Date,
                Open = g.First().Open,
                High = g.Max(q => q.High),
                Low = g.Min(q => q.Low),
                Close = g.Last().Close,
                Volume = g.Sum(q => q.Volume)
            });
    }
    
    private IEnumerable<Quote> AggregateToMonthly(IEnumerable<Quote> dailyQuotes)
    {
        return dailyQuotes
            .GroupBy(q => new { q.Date.Year, q.Date.Month })
            .Select(g => new Quote
            {
                Date = g.Last().Date,
                Open = g.First().Open,
                High = g.Max(q => q.High),
                Low = g.Min(q => q.Low),
                Close = g.Last().Close,
                Volume = g.Sum(q => q.Volume)
            });
    }
    
    private TimeframeAnalysis AnalyzeTimeframe(IEnumerable<Quote> quotes, string timeframe)
    {
        var quotesList = quotes.ToList();
        
        var (shortPeriod, longPeriod, minRequired) = timeframe switch
        {
            "1D" => (50, 200, 210),
            "1W" => (10, 40, 50),
            "1M" => (6, 24, 30), 
            _ => (50, 200, 210)
        };
        
        if (quotesList.Count < minRequired) 
        {
            return new TimeframeAnalysis
            {
                Timeframe = timeframe,
                TimeframeDecision = "INSUFFICIENT DATA",
                LatestPrice = (double)(quotesList.LastOrDefault()?.Close ?? 0),
                IndicatorSignals = new List<IndicatorSignal>()
            };
        }

        var signals = new List<IndicatorSignal>
        {
            CalculateRsiSignal(quotesList, 14),
            CalculateMacdSignal(quotesList, 12, 26, 9),
            CalculateStochasticSignal(quotesList, 14, 3),
            CalculateAdxSignal(quotesList, 14), 
            CalculateCciSignal(quotesList, 20),
            
            CalculateSmaSignal(quotesList, shortPeriod, longPeriod), 
            CalculateEmaSignal(quotesList, shortPeriod, longPeriod), 
            CalculateWmaSignal(quotesList, shortPeriod), 
            CalculateBollingerSignal(quotesList, 20), 
            CalculateVolumeMaSignal(quotesList, 20)
        };

        string decision = DetermineTimeframeDecision(signals);

        return new TimeframeAnalysis
        {
            Timeframe = timeframe,
            TimeframeDecision = decision,
            LatestPrice = (double)(quotesList.LastOrDefault()?.Close ?? 0),
            IndicatorSignals = signals
        };
    }
    
    private string DetermineTimeframeDecision(List<IndicatorSignal> signals)
    {
        int score = 0;
        foreach (var signal in signals)
        {
            if (signal.Signal == "BUY") score += 1;
            else if (signal.Signal == "SELL") score -= 1;
        }
        
        if (score >= 5) return "STRONG BUY";
        if (score >= 1) return "BUY";
        if (score <= -5) return "STRONG SELL";
        if (score <= -1) return "SELL";
        
        return "HOLD";
    }

    private string DetermineOverallDecision(string daily, string weekly, string monthly)
    {
        var decisions = new Dictionary<string, int>
        {
            {"BUY", 1}, {"STRONG BUY", 2},
            {"SELL", -1}, {"STRONG SELL", -2},
            {"HOLD", 0}, {"INSUFFICIENT DATA", 0}
        };

        int overallScore = 
            (decisions.GetValueOrDefault(daily, 0) * 1) + 
            (decisions.GetValueOrDefault(weekly, 0) * 2) + 
            (decisions.GetValueOrDefault(monthly, 0) * 3); 

        if (overallScore >= 6) return "STRONG BUY";
        if (overallScore >= 1) return "BUY";
        if (overallScore <= -6) return "STRONG SELL";
        if (overallScore <= -1) return "SELL";
        
        return "NEUTRAL (HOLD)";
    }
}