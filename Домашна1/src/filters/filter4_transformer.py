import polars as pl

class DataTransformer:
    def transform(self, raw_candles: list, symbol: str) -> pl.DataFrame:
        if not raw_candles:
            return pl.DataFrame()
        
        df = pl.DataFrame(raw_candles, schema={
            "timestamp": pl.Int64, 
            "open": pl.Float64, 
            "high": pl.Float64,
            "low": pl.Float64, 
            "close": pl.Float64, 
            "volume": pl.Float64,
        }, orient="row")
        
        return df.with_columns([
            pl.lit(symbol).alias("symbol"),
            pl.from_epoch(pl.col("timestamp"), "ms").dt.replace_time_zone("UTC").alias("datetime"),
            (pl.col("high") - pl.col("low")).alias("range"),
            ((pl.col("close") - pl.col("open")) / pl.col("open") * 100).alias("change")
        ]).select([
            "symbol", "datetime", "open", "high", "low", "close", "volume", "range", "change"
        ])