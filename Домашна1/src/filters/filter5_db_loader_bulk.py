import polars as pl
import asyncpg
from typing import List, Optional
import logging

logger = logging.getLogger(__name__)

class BulkBatchLoader:
    def __init__(self, db_pool: asyncpg.Pool):
        self.db = db_pool
    
    async def load_multiple_dataframes(self, dfs: List[pl.DataFrame]) -> Optional[int]:
        if not dfs or all(df.is_empty() for df in dfs):
            logger.warning("(>>)  Сите DataFrame-и се празни, прескокнување на масовното (bulk) полнење")
            return 0
        
        try:
            all_records = []
            total_symbols = 0
            total_raw_rows = 0
            
            for df in dfs:
                if not df.is_empty():
                    records = df.select([
                        "symbol", "datetime", "open", "high", "low", 
                        "close", "volume", "range", "change"
                    ]).rows()
                    all_records.extend(records)
                    total_symbols += 1
                    total_raw_rows += len(df)
            
            if not all_records:
                logger.warning("(>>) Нема записи за вчитување по филтрирањето")
                return 0
            
            async with self.db.acquire() as conn:
                await conn.copy_records_to_table(
                    'ohlcv',
                    records=all_records,
                    columns=[
                        'symbol', 'timestamp', 'open', 'high', 'low', 
                        'close', 'volume', 'range', 'change'
                    ]
                )
            
            logger.info(f"(S) Масовно (bulk) полнење на {len(all_records)} редици од вкупно {total_symbols} симболи")
            return len(all_records)
            
        except Exception as e:
            logger.error(f"(X) Грешка при масовно (bulk) полнење: {e}")
            logger.debug(f"Детали за грешката: {str(e)[:200]}")
            return None
    
    async def load_parquet_files(self, file_paths: List[str]) -> Optional[int]:
        try:
            dfs = [pl.read_parquet(fp) for fp in file_paths if pl.read_parquet(fp).shape[0] > 0]
            return await self.load_multiple_dataframes(dfs)
        except Exception as e:
            logger.error(f"(X) Грешка при вчитувањето на parquet batch: {e}")
            return None
