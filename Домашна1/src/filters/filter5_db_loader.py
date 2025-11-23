import polars as pl
import asyncpg
from typing import Optional
import logging

logger = logging.getLogger(__name__)

class BulkLoader:
    def __init__(self, db_pool: asyncpg.Pool):
        self.db = db_pool

    async def load_dataframe(self, df: pl.DataFrame) -> Optional[int]:
        if df.is_empty():
            logger.warning("(>>) Празен DataFrame, прескокнување на полнењето")
            return 0
        
        try:
            records = df.select([
                "symbol", "datetime", "open", "high", "low", 
                "close", "volume", "range", "change"
            ]).rows()
            
            async with self.db.acquire() as conn:
                await conn.copy_records_to_table(
                    'ohlcv',
                    records=records,
                    columns=[
                        'symbol', 'timestamp', 'open', 'high', 'low', 
                        'close', 'volume', 'range', 'change'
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