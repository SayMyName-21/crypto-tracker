import polars as pl

class DataTransformer:
    def transform(self, raw_candles: list, symbol: str) -> pl.DataFrame:
        """
        Transforms raw OHLCV candles from exchange format to database format.
        
        Input: List of [timestamp_ms, open, high, low, close, volume, quotevolume, numbertrades]
        Output: Polars DataFrame with columns matching CryptocurrencyPrices schema
        """
        if not raw_candles:
            return pl.DataFrame()
        
        # Check if raw_candles have 6 or 8 elements (some exchanges return different formats)
        first_candle = raw_candles[0]
        
        if len(first_candle) >= 8:
            # Format with quotevolume and n_trades
            df = pl.DataFrame(raw_candles, schema={
                "timestamp": pl.Int64, 
                "open": pl.Float64, 
                "high": pl.Float64,
                "low": pl.Float64, 
                "close": pl.Float64, 
                "volume": pl.Float64,
                "quotevolume": pl.Float64,
                "numbertrades": pl.Int64,
            }, orient="row")
        else:
            # Basic format (6 elements)
            df = pl.DataFrame(raw_candles, schema={
                "timestamp": pl.Int64, 
                "open": pl.Float64, 
                "high": pl.Float64,
                "low": pl.Float64, 
                "close": pl.Float64, 
                "volume": pl.Float64,
            }, orient="row")
            
            # Add missing columns with null values
            df = df.with_columns([
                pl.lit(None).cast(pl.Float64).alias("quotevolume"),
                pl.lit(None).cast(pl.Int64).alias("numbertrades"),
            ])
        
        # Transform to match CryptocurrencyPrices schema
        return df.with_columns([
            pl.lit(symbol).alias("symbol"),
            pl.from_epoch(pl.col("timestamp"), "ms").dt.replace_time_zone("UTC").alias("timestamp"),
            (pl.col("high") - pl.col("low")).alias("range"),
            ((pl.col("close") - pl.col("open")) / pl.col("open") * 100).alias("change")
        ]).select([
            "symbol", "timestamp", "open", "high", "low", "close", 
            "volume", "quotevolume", "numbertrades", "range", "change"
        ])