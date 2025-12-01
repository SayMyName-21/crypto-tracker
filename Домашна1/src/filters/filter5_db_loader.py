import polars as pl
import asyncpg
from typing import Optional
import logging

logger = logging.getLogger(__name__)

class BulkLoader:
    def __init__(self, db_pool: asyncpg.Pool):
        self.db = db_pool

    async def _fetch_crypto_ids(self, conn, symbols: list[str]) -> dict[str, int]:
        """Fetch cryptocurrency IDs from Cryptocurrencies table"""
        rows = await conn.fetch(
            """
            SELECT Symbol, Id 
            FROM Cryptocurrencies 
            WHERE Symbol = ANY($1)
            """,
            symbols
        )
        return {row["symbol"]: row["id"] for row in rows}

    async def load_dataframe(self, df: pl.DataFrame) -> Optional[int]:
        if df.is_empty():
            logger.warning("(>>) Празен DataFrame, прескокнување на полнењето")
            return 0
    
        try:
            async with self.db.acquire() as conn:
                # 1) Extract unique symbols
                symbols = df["symbol"].unique().to_list()
    
                # 2) Fetch their IDs from DB
                symbol_to_id = await self._fetch_crypto_ids(conn, symbols)
    
                # Safety check
                missing = [s for s in symbols if s not in symbol_to_id]
                if missing:
                    raise ValueError(f"Symbols not found in Cryptocurrencies: {missing}")
    
                # 3) Replace symbol → CryptocurrencyId using Polars
                df = df.with_columns(
                    pl.col("symbol").map_dict(symbol_to_id).alias("cryptocurrencyid")
                ).drop("symbol")
    
                # 4) Convert to list of rows with correct column order
                records = df.select([
                    "cryptocurrencyid", "timestamp", 
                    "open", "high", "low",
                    "close", "volume", "quotevolume", "numbertrades",
                    "range", "change"
                ]).rows()
    
                # 5) Insert using COPY
                await conn.copy_records_to_table(
                    'cryptocurrencyprices',
                    records=records,
                    columns=[
                        'cryptocurrencyid', 'timestamp',
                        'open', 'high', 'low',
                        'close', 'volume', 'quotevolume', 'numberTrades',
                        'range', 'change'
                    ]
                )
    
            logger.info(f"(S) Вчитување на {len(records)} редици")
            return len(records)
    
        except Exception as e:
            logger.error(f"(X) Грешка при полнење на базата на податоци: {e}")
            return None


    async def load_parquet(self, file_path: str) -> Optional[int]:
        try:
            df = pl.read_parquet(file_path)
            return await self.load_dataframe(df)
        except Exception as e:
            logger.error(f"(X) Грешка при parquet вчитување: {e}")
            return None