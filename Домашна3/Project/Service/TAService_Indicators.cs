
using Skender.Stock.Indicators;
using System.Linq;
using System.Collections.Generic;
using System;
using Domain.Models;

namespace Service;

public partial class TaService
{

    // --- 1. RSI --- 
    private const int RsiPeriod = 14;
    private const double RsiOverbought = 70.0;
    private const double RsiOversold = 30.0;

    public IndicatorSignal CalculateRsiSignal(IEnumerable<Quote> quotes)
    {
        var rsiResults = quotes.GetRsi(RsiPeriod);
        var latestRsi = (double)rsiResults.LastOrDefault(r => r.Rsi.HasValue)?.Rsi.GetValueOrDefault()!;
        string signal;
        if (latestRsi > RsiOverbought) signal = "SELL";
        else if (latestRsi < RsiOversold) signal = "BUY";
        else signal = "HOLD";
        return new IndicatorSignal
            { Name = $"RSI ({RsiPeriod})", Type = "Oscillator", LatestValue = latestRsi, Signal = signal };
    }

    // --- 2. MACD --- 
    private const int MacdFastPeriod = 12;
    private const int MacdSlowPeriod = 26;
    private const int MacdSignalPeriod = 9;

    public IndicatorSignal CalculateMacdSignal(IEnumerable<Quote> quotes)
    {
        var macdResults = quotes.GetMacd(MacdFastPeriod, MacdSlowPeriod, MacdSignalPeriod);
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
            Name = $"MACD ({MacdFastPeriod}, {MacdSlowPeriod}, {MacdSignalPeriod})", Type = "Oscillator",
            LatestValue = latestHist, Signal = signal
        };
    }

    // --- 3. Stochastic Oscillator --- 
    private const int StochKPeriod = 14;
    private const int StochDPeriod = 3;
    private const double StochOverbought = 80.0;
    private const double StochOversold = 20.0;

    public IndicatorSignal CalculateStochasticSignal(IEnumerable<Quote> quotes)
    {
        var stochResults = quotes.GetStoch(StochKPeriod, StochDPeriod);
        var latestTwo = stochResults.Where(r => r.K.HasValue && r.D.HasValue).OrderByDescending(r => r.Date).Take(2)
            .ToList();
        string signal = "HOLD";
        double latestK = 0;
        if (latestTwo.Count >= 2)
        {
            var current = latestTwo[0];
            var previous = latestTwo[1];
            latestK = (double)current.K.Value;
            if ((double)current.K.Value > (double)current.D.Value &&
                (double)previous.K.Value <= (double)previous.D.Value &&
                (double)current.K.Value < StochOversold) signal = "BUY";
            else if ((double)current.K.Value < (double)current.D.Value &&
                     (double)previous.K.Value >= (double)previous.D.Value &&
                     (double)current.K.Value > StochOverbought) signal = "SELL";
            else if ((double)current.K.Value > StochOversold && (double)previous.K.Value <= StochOversold)
                signal = "BUY";
            else if ((double)current.K.Value < StochOverbought && (double)previous.K.Value >= StochOverbought)
                signal = "SELL";
        }

        return new IndicatorSignal
        {
            Name = $"Stochastic ({StochKPeriod}, {StochDPeriod})", Type = "Oscillator", LatestValue = latestK,
            Signal = signal
        };
    }

    // --- 4. ADX (Average Directional Index) ---
    private const int AdxPeriod = 14;

    public IndicatorSignal CalculateAdxSignal(IEnumerable<Quote> quotes)
    {
        var adxResults = quotes.GetAdx(AdxPeriod);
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
            Name = $"ADX ({AdxPeriod})",
            Type = "Oscillator",
            LatestValue = latestAdx,
            Signal = signal
        };
    }

    private const int CciPeriod = 20;
    private const double CciOverbought = 100.0;
    private const double CciOversold = -100.0;

    public IndicatorSignal CalculateCciSignal(IEnumerable<Quote> quotes)
    {
        var cciResults = quotes.GetCci(CciPeriod);
        var latestCci = (double)cciResults.LastOrDefault(r => r.Cci.HasValue)?.Cci.GetValueOrDefault()!;

        string signal;
        if (latestCci > CciOverbought) signal = "SELL"; 
        else if (latestCci < CciOversold) signal = "BUY"; 
        else signal = "HOLD";

        return new IndicatorSignal
        {
            Name = $"CCI ({CciPeriod})",
            Type = "Oscillator",
            LatestValue = latestCci,
            Signal = signal
        };
    }

    private const int ShortMaPeriod = 50;
    private const int LongMaPeriod = 200;

    // --- 6. SMA (Simple Moving Average) ---
    public IndicatorSignal CalculateSmaSignal(IEnumerable<Quote> quotes)
    {
        var smaShort = quotes.GetSma(ShortMaPeriod);
        var smaLong = quotes.GetSma(LongMaPeriod);

        var currentShort = (double)smaShort.LastOrDefault(r => r.Sma.HasValue)?.Sma.GetValueOrDefault()!;
        var currentLong = (double)smaLong.LastOrDefault(r => r.Sma.HasValue)?.Sma.GetValueOrDefault()!;

        string signal = "HOLD";

        if (currentShort > currentLong) signal = "BUY";
        else if (currentShort < currentLong) signal = "SELL";

        return new IndicatorSignal
        {
            Name = $"SMA ({ShortMaPeriod}/{LongMaPeriod})",
            Type = "Moving Average",
            LatestValue = currentShort,
            Signal = signal
        };
    }

    // --- 7. EMA (Exponential Moving Average) ---
    public IndicatorSignal CalculateEmaSignal(IEnumerable<Quote> quotes)
    {
        var emaShort = quotes.GetEma(ShortMaPeriod);
        var emaLong = quotes.GetEma(LongMaPeriod);

        var currentShort = (double)emaShort.LastOrDefault(r => r.Ema.HasValue)?.Ema.GetValueOrDefault()!;
        var currentLong = (double)emaLong.LastOrDefault(r => r.Ema.HasValue)?.Ema.GetValueOrDefault()!;

        string signal = "HOLD";

        if (currentShort > currentLong) signal = "BUY";
        else if (currentShort < currentLong) signal = "SELL";

        return new IndicatorSignal
        {
            Name = $"EMA ({ShortMaPeriod}/{LongMaPeriod})",
            Type = "Moving Average",
            LatestValue = currentShort,
            Signal = signal
        };
    }

    // --- 8. WMA (Weighted Moving Average) ---
    public IndicatorSignal CalculateWmaSignal(IEnumerable<Quote> quotes)
    {
        var wmaResults = quotes.GetWma(ShortMaPeriod);
        var latestWma = (double)wmaResults.LastOrDefault(r => r.Wma.HasValue)?.Wma.GetValueOrDefault()!;
        var latestPrice = (double)quotes.Last().Close;

        string signal = "HOLD";

        if (latestPrice > latestWma) signal = "BUY";
        else if (latestPrice < latestWma) signal = "SELL";

        return new IndicatorSignal
        {
            Name = $"WMA ({ShortMaPeriod})",
            Type = "Moving Average",
            LatestValue = latestWma,
            Signal = signal
        };
    }

    // --- 9. Bollinger Bands ---
    private const int BbPeriod = 20;
    private const double BbStdDev = 2;

    public IndicatorSignal CalculateBollingerSignal(IEnumerable<Quote> quotes)
    {
        var bbResults = quotes.GetBollingerBands(BbPeriod, BbStdDev);
        var latestResult = bbResults.LastOrDefault(r => r.Sma.HasValue);
        var latestPrice = quotes.Last().Close;

        string signal = "HOLD";
        double latestMiddle = (double)latestResult?.Sma.GetValueOrDefault()!;

        if (latestResult != null)
        {
            var upper = latestResult.UpperBand.GetValueOrDefault();
            var lower = latestResult.LowerBand.GetValueOrDefault();
            
            if (latestPrice < (decimal)lower) signal = "BUY"; 
            else if (latestPrice > (decimal)upper) signal = "SELL";
        }

        return new IndicatorSignal
        {
            Name = $"Bollinger Bands ({BbPeriod})",
            Type = "Moving Average",
            LatestValue = latestMiddle,
            Signal = signal
        };
    }

    // --- 10. Volume Moving Average (VMA) ---
    private const int VmaPeriod = 20;

    public IndicatorSignal CalculateVolumeMaSignal(IEnumerable<Quote> quotes)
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

        var vmaResults = volumeQuotes.GetSma(VmaPeriod);

        var latestVmaDecimal = vmaResults.LastOrDefault(r => r.Sma.HasValue)?.Sma.GetValueOrDefault();
        var latestVolumeDecimal = quotes.Last().Volume;

        double latestVma = (double)latestVmaDecimal!;
        double latestVolume = (double)latestVolumeDecimal;

        string signal = "HOLD";

        if (latestVolume > latestVma * 1.5) signal = "BUY";
        else if (latestVolume < latestVma * 0.5) signal = "SELL";

        return new IndicatorSignal
        {
            Name = $"VMA ({VmaPeriod})",
            Type = "Moving Average",
            LatestValue = latestVma,
            Signal = signal
        };
    }
}