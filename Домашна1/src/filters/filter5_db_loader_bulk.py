import polars as pl
import asyncpg
from typing import Optional, List
import logging

logger = logging.getLogger(__name__)

class BulkBatchLoader:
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

    async def load_multiple_dataframes(self, dataframes: List[pl.DataFrame]) -> Optional[int]:
        """
        Combines multiple dataframes and performs a single bulk insert.
        Each dataframe should have: symbol, datetime, open, high, low, close, volume, quotevolume, numbertrades, range, change
        """
        if not dataframes:
            logger.warning("(>>) Празна листа на DataFrame-ови, прескокнување на полнењето")
            return 0

        try:
            # Combine all dataframes
            combined_df = pl.concat(dataframes, how="vertical")
            
            if combined_df.is_empty():
                logger.warning("(>>) Комбиниран DataFrame е празен")
                return 0

            async with self.db.acquire() as conn:
                # 1) Extract unique symbols
                symbols = combined_df["symbol"].unique().to_list()

                # 2) Fetch their IDs from DB
                symbol_to_id = await self._fetch_crypto_ids(conn, symbols)

                # Safety check
                missing = [s for s in symbols if s not in symbol_to_id]
                if missing:
                    raise ValueError(f"Symbols not found in Cryptocurrencies: {missing}")

                # 3) Replace symbol → CryptocurrencyId using Polars
                combined_df = combined_df.with_columns(
                    pl.col("symbol").map_dict(symbol_to_id).alias("cryptocurrencyid")
                ).drop("symbol")

                # 4) Convert to list of rows with correct column order
                records = combined_df.select([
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
                        'close', 'volume', 'quotevolume', 'numbertrades',
                        'range', 'change'
                    ]
                )

            logger.info(f"(S) Bulk вчитување на {len(records)} редици од {len(dataframes)} DataFrame-ови")
            return len(records)

        except Exception as e:
            logger.error(f"(X) Грешка при bulk полнење на базата на податоци: {e}")
            return None