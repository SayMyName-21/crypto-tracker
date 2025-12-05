// using System.Diagnostics;
// using Microsoft.Extensions.Configuration;
// using Microsoft.Extensions.Logging;
//
// namespace Service;
//
// public class DataFillerService{
//     private readonly ILogger<DataFillerService> _logger;
//     private readonly IConfiguration _configuration;
//
//     public DataFillerService(
//         ILogger<DataFillerService> logger,
//         IConfiguration configuration)
//     {
//         _logger = logger;
//         _configuration = configuration;
//     }
//
//     public async Task RunDatabaseFillerAsync()
//     {
//         _logger.LogInformation("Starting Python script execution");
//
//         var pythonPath = _configuration["PythonScript:PythonPath"] ?? "python";
//         var scriptPath = _configuration["PythonScript:ScriptPath"] ?? "orchestrator.py";
//         var workingDirectory = _configuration["PythonScript:WorkingDirectory"] 
//             ?? @"C:\Users\Martin\RiderProjects\dasproektdomasno3\Домашна1\";
//
//         var psi = new ProcessStartInfo
//         {
//             FileName = pythonPath,
//             Arguments = scriptPath,
//             WorkingDirectory = workingDirectory,
//             RedirectStandardOutput = true,
//             RedirectStandardError = true,
//             CreateNoWindow = true,
//             UseShellExecute = false
//         };
//
//         var process = new Process { StartInfo = psi };
//
//         process.OutputDataReceived += (sender, e) => 
//         {
//             if (e.Data != null)
//                 _logger.LogInformation("[PYTHON] {Output}", e.Data);
//         };
//
//         process.ErrorDataReceived += (sender, e) => 
//         {
//             if (e.Data != null)
//                 _logger.LogError("[PYTHON-ERR] {Error}", e.Data);
//         };
//
//         process.Start();
//         process.BeginOutputReadLine();
//         process.BeginErrorReadLine();
//
//         await process.WaitForExitAsync();
//
//         if (process.ExitCode != 0)
//         {
//             _logger.LogError("Python script exited with code {ExitCode}", process.ExitCode);
//             throw new Exception($"Python script failed with exit code {process.ExitCode}");
//         }
//
//         _logger.LogInformation("Python script completed successfully");
//     }
// }

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ccxt.pro;
using Domain.Models;
using System.Collections.Concurrent;
using ccxt;

namespace Service;

public class DataFillerService
{
    private readonly ILogger<DataFillerService> _logger;
    private readonly IDbContextFactory<CryptoDbContext> _dbContextFactory;
    private readonly Exchange _exchangeClient;
    private readonly string _exchangeId;

    public DataFillerService(
        ILogger<DataFillerService> logger,
        IConfiguration configuration,
        IDbContextFactory<CryptoDbContext> dbContextFactory)
    {
        _logger = logger;
        _dbContextFactory = dbContextFactory;

        _exchangeId = configuration["Crypto:ExchangeId"] ?? "binance";

        try
        {
            if (_exchangeId.Equals("binance", StringComparison.OrdinalIgnoreCase))
            {
                _exchangeClient = new ccxt.pro.binance();
            }
            else
            {
                throw new NotSupportedException($"Exchange ID '{_exchangeId}' is not configured.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to instantiate CCXT Exchange client for {ExchangeId}", _exchangeId);
            throw;
        }
    }

    public async Task RunDatabaseFillerAsync()
    {
        _logger.LogInformation("Starting Cryptocurrency Historical Data Filler");
        var startTime = DateTime.UtcNow;
        int totalPricesInserted = 0;
        int maxSymbols = 1000;

        try
        {
            await _exchangeClient.LoadMarkets();

            var allSymbols = _exchangeClient.symbols
                .Select(s => s.ToString())
                .Where(s => s != null && s.EndsWith("/USDT"))
                .ToList();

            var activeSymbols = await FilterActiveSymbolsAsync(allSymbols);
            _logger.LogInformation("Found {Total} symbols, {Active} have activity in last 7 days",
                allSymbols.Count, activeSymbols.Count);

            var exclusionSymbols = new List<string>
            {
                "USDT/USDT", 
                "USDC/USDT", 
                "BUSD/USDT", 
                "DAI/USDT", 
                "TUSD/USDT", 
                "USDP/USDT", 
                "GUSD/USDT", 
                "BETH/USDT", 
                "WBTC/USDT", 
                "WETH/USDT", 
                "REN/USDT", 
                "HBTC/USDT", 
                "HETH/USDT", 
                "STETH/USDT", 
                "LIDO/USDT", 
                "TETH/USDT", 
                "AETH/USDT", 
                "SUSD/USDT", 
                "EURS/USDT", 
                "CUSDC/USDT", 
                "CDAI/USDT", 
                "UST/USDT", 
                "LUNA/USDT", 
                "FTT/USDT", 
                "LEVER/USDT", 
                "PAX/USDT", 
                "PAXG/USDT", 
                "TRX/USDT"
            };

            await using (var dbContext = await _dbContextFactory.CreateDbContextAsync())
            {
                var existingSymbols = await dbContext.Cryptocurrencies
                    .Select(c => c.Symbol)
                    .ToListAsync();

                var newSymbols = activeSymbols.Except(existingSymbols).Except(exclusionSymbols).ToList();

                foreach (var symbol in newSymbols)
                {
                    if (symbol != null) dbContext.Cryptocurrencies.Add(new Cryptocurrency { Symbol = symbol });
                }

                if (newSymbols.Any())
                {
                    await dbContext.SaveChangesAsync();
                    _logger.LogInformation("Added {Count} new cryptocurrencies", newSymbols.Count);
                }
            }

            Dictionary<string, int> cryptoIds;
            await using (var dbContext = await _dbContextFactory.CreateDbContextAsync())
            {
                var symbolsToProcess = allSymbols.Take(maxSymbols).ToList();
                cryptoIds = await dbContext.Cryptocurrencies
                    .Where(c => symbolsToProcess.Contains(c.Symbol))
                    .ToDictionaryAsync(c => c.Symbol, c => c.Id);
            }

            _logger.LogInformation("Processing {Count} symbols", cryptoIds.Count);

            // Process symbols with controlled concurrency
            var semaphore = new SemaphoreSlim(10); // Limit to 10 concurrent operations
            var tasks = cryptoIds.Select(async kvp =>
            {
                await semaphore.WaitAsync();
                try
                {
                    return await FetchAndInsertSymbolData(kvp.Key, kvp.Value);
                }
                finally
                {
                    semaphore.Release();
                }
            });

            var results = await Task.WhenAll(tasks);
            totalPricesInserted = results.Sum();

            _logger.LogInformation(
                "Historical data fill completed in {Time:N2} seconds. Total prices inserted: {Count}",
                (DateTime.UtcNow - startTime).TotalSeconds,
                totalPricesInserted);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fatal error during historical data filling.");
            throw;
        }
    }

    private async Task<List<string>> FilterActiveSymbolsAsync(List<string> symbols)
    {
        var activeSymbols = new ConcurrentBag<string>();
        var sevenDaysAgo = DateTime.UtcNow.AddDays(-7);
        var sevenDaysAgoMs = new DateTimeOffset(sevenDaysAgo).ToUnixTimeMilliseconds();

        var semaphore = new SemaphoreSlim(10); // Limit concurrent API calls
        var tasks = symbols.Select(async symbol =>
        {
            await semaphore.WaitAsync();
            try
            {
                // Fetch recent OHLCV data (last 7 days)
                var recentCandles = await _exchangeClient.FetchOHLCV(symbol, "1d", sevenDaysAgoMs, 7);

                if (recentCandles != null && recentCandles.Any())
                {
                    activeSymbols.Add(symbol);
                }

                await Task.Delay(50); // Small delay to avoid rate limiting
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Could not check activity for {Symbol}: {Message}", symbol, ex.Message);
            }
            finally
            {
                semaphore.Release();
            }
        });

        await Task.WhenAll(tasks);

        return activeSymbols.ToList();
    }

    private async Task<int> FetchAndInsertSymbolData(string symbol, int cryptocurrencyId)
    {
        // Create a NEW DbContext for this operation
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

        try
        {
            // Check for existing data
            var lastPriceTimestamp = await dbContext.Cryptocurrencyprices
                .Where(p => p.Cryptocurrencyid == cryptocurrencyId)
                .OrderByDescending(p => p.Timestamp)
                .Select(p => p.Timestamp)
                .FirstOrDefaultAsync();

            var sinceDate = lastPriceTimestamp != default
                ? lastPriceTimestamp.AddDays(1) // Start from next day to avoid duplicates
                : new DateTime(2014, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            long sinceMs = new DateTimeOffset(sinceDate).ToUnixTimeMilliseconds();

            if (sinceDate >= DateTime.UtcNow.AddDays(-1).Date)
            {
                _logger.LogInformation("Symbol {Symbol} is up-to-date. Skipping.", symbol);
                return 0;
            }

            _logger.LogInformation("Fetching data for {Symbol} since {Date:yyyy-MM-dd}", symbol, sinceDate);

            var allCandles = new List<OHLCV>();

            // Fetch OHLCV data
            while (true)
            {
                var ohlcvList = await _exchangeClient.FetchOHLCV(symbol, "1d", sinceMs, 1000);

                if (ohlcvList == null || !ohlcvList.Any())
                    break;

                allCandles.AddRange(ohlcvList);

                sinceMs = (long)ohlcvList.Last().timestamp! + 24 * 60 * 60 * 1000;

                if (sinceMs > new DateTimeOffset(DateTime.UtcNow).ToUnixTimeMilliseconds())
                    break;

                await Task.Delay(100);
            }

            // Transform to price entities
            var newPrices = allCandles
                .Where(c => c.timestamp >= new DateTimeOffset(sinceDate).ToUnixTimeMilliseconds())
                .Select(candle => new Cryptocurrencyprice
                {
                    Cryptocurrencyid = cryptocurrencyId,
                    Timestamp = DateTimeOffset.FromUnixTimeMilliseconds((long)candle.timestamp!).UtcDateTime,
                    Open = (decimal)candle.open!,
                    High = (decimal)candle.high!,
                    Low = (decimal)candle.low!,
                    Close = (decimal)candle.close!,
                    Volume = (decimal)candle.volume!,
                    Range = (decimal)(candle.high - candle.low),
                    Change = (decimal)((candle.close - candle.open) / candle.open)
                })
                .ToList();

            if (!newPrices.Any())
            {
                _logger.LogInformation("No new records for {Symbol}", symbol);
                return 0;
            }

            // Insert in batches to avoid huge transactions
            const int batchSize = 1000;
            int inserted = 0;

            for (int i = 0; i < newPrices.Count; i += batchSize)
            {
                var batch = newPrices.Skip(i).Take(batchSize).ToList();
                dbContext.Cryptocurrencyprices.AddRange(batch);
                await dbContext.SaveChangesAsync();
                inserted += batch.Count;
            }

            _logger.LogInformation("Inserted {Count} records for {Symbol}", inserted, symbol);
            return inserted;
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("duplicate key") == true)
        {
            _logger.LogWarning("Duplicate key detected for {Symbol}, skipping", symbol);
            return 0;
        }
        catch (Exception ex) when (ex is ExchangeError || ex is RateLimitExceeded)
        {
            _logger.LogError(ex, "API error for {Symbol}", symbol);
            return 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error processing {Symbol}", symbol);
            return 0;
        }
    }
}