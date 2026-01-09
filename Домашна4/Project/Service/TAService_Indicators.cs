using Skender.Stock.Indicators;
using System.Linq;
using System.Collections.Generic;
using System;
using Domain.Models;

namespace Service;

public partial class TaService
{
    // --- 1. RSI --- 
    private const double RsiOverbought = 70.0;
    private const double RsiOversold = 30.0;

    public IndicatorSignal CalculateRsiSignal(IEnumerable<Quote> quotes, int period)
    {
        var rsiResults = quotes.GetRsi(period);
        var latestRsi = (double)rsiResults.LastOrDefault(r => r.Rsi.HasValue)?.Rsi.GetValueOrDefault()!;
        string signal;
        if (latestRsi > RsiOverbought) signal = "SELL";
        else if (latestRsi < RsiOversold) signal = "BUY";
        else signal = "HOLD";
        return new IndicatorSignal
            { Name = $"RSI ({period})", Type = "Oscillator", LatestValue = latestRsi, Signal = signal };
    }

    // --- 2. MACD --- 
    public IndicatorSignal CalculateMacdSignal(IEnumerable<Quote> quotes, int fastPeriod, int slowPeriod, int signalPeriod)
    {
        var macdResults = quotes.GetMacd(fastPeriod, slowPeriod, signalPeriod);
        var latestTwo = macdResults.Where(r => r.Macd.HasValue && r.Signal.HasValue).OrderByDescending(r => r.Date)
            .Take(2).ToList();
        string signal = "HOLD";
        double latestHist = 0;
        if (latestTwo.Count >= 2)
        {
            var current = latestTwo[0];
            var previous = latestTwo[1];
            double currentMacd = (double)current.Macd!.Value;
            double currentSignal = (double)current.Signal!.Value;
            double previousMacd = (double)previous.Macd!.Value;
            double previousSignal = (double)previous.Signal!.Value;
            latestHist = (double)current.Histogram.GetValueOrDefault();
            if (currentMacd > currentSignal && previousMacd <= previousSignal) signal = "BUY";
            else if (currentMacd < currentSignal && previousMacd >= previousSignal) signal = "SELL";
        }

        return new IndicatorSignal
        {
            Name = $"MACD ({fastPeriod}, {slowPeriod}, {signalPeriod})", Type = "Oscillator",
            LatestValue = latestHist, Signal = signal
        };
    }

    // --- 3. Stochastic Oscillator --- 
    private const double StochOverbought = 80.0;
    private const double StochOversold = 20.0;

    public IndicatorSignal CalculateStochasticSignal(IEnumerable<Quote> quotes, int kPeriod, int dPeriod)
    {
        var stochResults = quotes.GetStoch(kPeriod, dPeriod);
        var latestTwo = stochResults.Where(r => r.K.HasValue && r.D.HasValue).OrderByDescending(r => r.Date).Take(2)
            .ToList();
        string signal = "HOLD";
        double latestK = 0;
        if (latestTwo.Count >= 2)
        {
            var current = latestTwo[0];
            var previous = latestTwo[1];
            latestK = (double)current.K!.Value;
            if ((double)current.K.Value > (double)current.D!.Value &&
                (double)previous.K!.Value <= (double)previous.D!.Value &&
                (double)current.K.Value < StochOversold) signal = "BUY";
            else if ((double)current.K.Value < (double)current.D.Value &&
                     (double)previous.K!.Value >= (double)previous.D!.Value &&
                     (double)current.K.Value > StochOverbought) signal = "SELL";
            else if ((double)current.K.Value > StochOversold && (double)previous.K!.Value <= StochOversold)
                signal = "BUY";
            else if ((double)current.K.Value < StochOverbought && (double)previous.K!.Value >= StochOverbought)
                signal = "SELL";
        }

        return new IndicatorSignal
        {
            Name = $"Stochastic ({kPeriod}, {dPeriod})", Type = "Oscillator", LatestValue = latestK,
            Signal = signal
        };
    }

    // --- 4. ADX (Average Directional Index) ---
    public IndicatorSignal CalculateAdxSignal(IEnumerable<Quote> quotes, int period)
    {
        var adxResults = quotes.GetAdx(period);
        var latestResult = adxResults.LastOrDefault(r => r.Adx.HasValue && r.Pdi.HasValue && r.Mdi.HasValue);

        string signal = "HOLD";
        double latestAdx = (double)latestResult?.Adx.GetValueOrDefault()!;

        if (latestResult != null)
        {
            double pdi = (double)latestResult.Pdi.GetValueOrDefault(); 
            double mdi = (double)latestResult.Mdi.GetValueOrDefault();

            if (pdi > mdi && latestAdx > 25) signal = "BUY";
            else if (mdi > pdi && latestAdx > 25) signal = "SELL"; 
        }

        return new IndicatorSignal
        {
            Name = $"ADX ({period})",
            Type = "Oscillator",
            LatestValue = latestAdx,
            Signal = signal
        };
    }

    // --- 5. CCI ---
    private const double CciOverbought = 100.0;
    private const double CciOversold = -100.0;

    public IndicatorSignal CalculateCciSignal(IEnumerable<Quote> quotes, int period)
    {
        var cciResults = quotes.GetCci(period);
        var latestCci = (double)cciResults.LastOrDefault(r => r.Cci.HasValue)?.Cci.GetValueOrDefault()!;

        string signal;
        if (latestCci > CciOverbought) signal = "SELL"; 
        else if (latestCci < CciOversold) signal = "BUY"; 
        else signal = "HOLD";

        return new IndicatorSignal
        {
            Name = $"CCI ({period})",
            Type = "Oscillator",
            LatestValue = latestCci,
            Signal = signal
        };
    }

    // --- 6. SMA (Simple Moving Average) ---
    public IndicatorSignal CalculateSmaSignal(IEnumerable<Quote> quotes, int shortPeriod, int longPeriod)
    {
        var smaShort = quotes.GetSma(shortPeriod);
        var smaLong = quotes.GetSma(longPeriod);

        var shortResult = smaShort.LastOrDefault(r => r.Sma.HasValue);
        var longResult = smaLong.LastOrDefault(r => r.Sma.HasValue);

        if (shortResult == null || longResult == null)
        {
            return new IndicatorSignal
            {
                Name = $"SMA ({shortPeriod}/{longPeriod})",
                Type = "Moving Average",
                LatestValue = 0,
                Signal = "HOLD"
            };
        }

        var currentShort = (double)shortResult.Sma!.Value;
        var currentLong = (double)longResult.Sma!.Value;

        string signal = "HOLD";

        if (currentShort > currentLong) signal = "BUY";
        else if (currentShort < currentLong) signal = "SELL";

        return new IndicatorSignal
        {
            Name = $"SMA ({shortPeriod}/{longPeriod})",
            Type = "Moving Average",
            LatestValue = currentShort,
            Signal = signal
        };
    }

    // --- 7. EMA (Exponential Moving Average) ---
    public IndicatorSignal CalculateEmaSignal(IEnumerable<Quote> quotes, int shortPeriod, int longPeriod)
    {
        var emaShort = quotes.GetEma(shortPeriod);
        var emaLong = quotes.GetEma(longPeriod);

        var shortResult = emaShort.LastOrDefault(r => r.Ema.HasValue);
        var longResult = emaLong.LastOrDefault(r => r.Ema.HasValue);

        if (shortResult == null || longResult == null)
        {
            return new IndicatorSignal
            {
                Name = $"EMA ({shortPeriod}/{longPeriod})",
                Type = "Moving Average",
                LatestValue = 0,
                Signal = "HOLD"
            };
        }

        var currentShort = (double)shortResult.Ema!.Value;
        var currentLong = (double)longResult.Ema!.Value;

        string signal = "HOLD";

        if (currentShort > currentLong) signal = "BUY";
        else if (currentShort < currentLong) signal = "SELL";

        return new IndicatorSignal
        {
            Name = $"EMA ({shortPeriod}/{longPeriod})",
            Type = "Moving Average",
            LatestValue = currentShort,
            Signal = signal
        };
    }

    // --- 8. WMA (Weighted Moving Average) ---
    public IndicatorSignal CalculateWmaSignal(IEnumerable<Quote> quotes, int period)
    {
        var wmaResults = quotes.GetWma(period);
        var wmaResult = wmaResults.LastOrDefault(r => r.Wma.HasValue);
        
        if (wmaResult == null)
        {
            return new IndicatorSignal
            {
                Name = $"WMA ({period})",
                Type = "Moving Average",
                LatestValue = 0,
                Signal = "HOLD"
            };
        }

        var latestWma = (double)wmaResult.Wma!.Value;
        var latestPrice = (double)quotes.Last().Close;

        string signal = "HOLD";

        if (latestPrice > latestWma) signal = "BUY";
        else if (latestPrice < latestWma) signal = "SELL";

        return new IndicatorSignal
        {
            Name = $"WMA ({period})",
            Type = "Moving Average",
            LatestValue = latestWma,
            Signal = signal
        };
    }

    // --- 9. Bollinger Bands ---
    private const double BbStdDev = 2;

    public IndicatorSignal CalculateBollingerSignal(IEnumerable<Quote> quotes, int period)
    {
        var bbResults = quotes.GetBollingerBands(period, BbStdDev);
        var latestResult = bbResults.LastOrDefault(r => r.Sma.HasValue);
        var latestPrice = quotes.Last().Close;

        string signal = "HOLD";
        double latestMiddle = 0;

        if (latestResult != null)
        {
            latestMiddle = (double)latestResult.Sma!.Value;
            var upper = latestResult.UpperBand.GetValueOrDefault();
            var lower = latestResult.LowerBand.GetValueOrDefault();
            
            if (latestPrice < (decimal)lower) signal = "BUY"; 
            else if (latestPrice > (decimal)upper) signal = "SELL";
        }

        return new IndicatorSignal
        {
            Name = $"Bollinger Bands ({period})",
            Type = "Moving Average",
            LatestValue = latestMiddle,
            Signal = signal
        };
    }

    // --- 10. Volume Moving Average (VMA) ---
    public IndicatorSignal CalculateVolumeMaSignal(IEnumerable<Quote> quotes, int period)
    {
        var volumeQuotes = quotes.Select(q => new Quote
        {
            Date = q.Date,
            Open = q.Volume,
            High = q.Volume,
            Low = q.Volume,
            Close = q.Volume,
            Volume = q.Volume
        }).ToList();

        var vmaResults = volumeQuotes.GetSma(period);

        var vmaResult = vmaResults.LastOrDefault(r => r.Sma.HasValue);
        
        if (vmaResult == null)
        {
            return new IndicatorSignal
            {
                Name = $"VMA ({period})",
                Type = "Moving Average",
                LatestValue = 0,
                Signal = "HOLD"
            };
        }

        var latestVmaDecimal = vmaResult.Sma!.Value;
        var latestVolumeDecimal = quotes.Last().Volume;

        double latestVma = (double)latestVmaDecimal;
        double latestVolume = (double)latestVolumeDecimal;

        string signal = "HOLD";

        if (latestVolume > latestVma * 1.5) signal = "BUY";
        else if (latestVolume < latestVma * 0.5) signal = "SELL";

        return new IndicatorSignal
        {
            Name = $"VMA ({period})",
            Type = "Moving Average",
            LatestValue = latestVma,
            Signal = signal
        };
    }
}