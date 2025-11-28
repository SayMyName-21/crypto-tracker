import asyncio
import logging
from datetime import datetime
from src.utils.database import get_db_pool
from src.filters.filter1_symbol_discovery import SymbolFilter
from src.filters.filter2_date_checker import DateRangeChecker
from src.filters.filter3_downloader import OHLCVDownloader
from src.filters.filter4_transformer import DataTransformer
from src.filters.filter5_db_loader import BulkLoader
from src.utils.config import settings
from src.filters.filter5_db_loader_bulk import BulkBatchLoader

logging.basicConfig(level=logging.INFO, format='%(asctime)s - %(levelname)s - %(message)s')
logger = logging.getLogger(__name__)

async def process_symbol(pool, semaphore, symbol: str, stats: dict):
    async with semaphore:
        checker = DateRangeChecker(pool)
        
        try:
            start_date, end_date = await checker.get_data_gap(symbol)
            
            if start_date >= end_date:
                stats['skipped'] += 1
                logger.info(f"(>>) {symbol}: ажуриран, прескокни")
                return 0
            
            logger.info(f"(o) {symbol}: превземање од {start_date.date()} до {end_date.date()}")
            
            async with OHLCVDownloader() as downloader:
                candles = await downloader.fetch_range(symbol, start_date, end_date)
                
                if not candles:
                    stats['empty'] += 1
                    logger.warning(f"(!)  {symbol}: не се вратени податоци")
                    return 0
                
                transformer = DataTransformer()
                df = transformer.transform(candles, symbol)
                
                if df.is_empty():
                    stats['empty'] += 1
                    logger.warning(f"(!)  {symbol}: празно после трансформирањето")
                    return 0
                
                loader = BulkLoader(pool)
                rows_loaded = await loader.load_dataframe(df)
                
                if rows_loaded and rows_loaded > 0:
                    stats['success'] += 1
                    logger.info(f"(V) {symbol}: {rows_loaded} редици вчитани")
                    return rows_loaded
                else:
                    stats['failed'] += 1
                    logger.error(f"(X) {symbol}: неуспешно полнење")
                    return 0
                    
        except Exception as e:
            stats['failed'] += 1
            logger.error(f"(X) {symbol}: {str(e)[:100]}")
            return 0

async def process_batch(pool, symbols: list, semaphore, stats: dict):
    tasks = [process_symbol(pool, semaphore, symbol, stats) for symbol in symbols]
    results = await asyncio.gather(*tasks, return_exceptions=True)
    
    valid_results = [r for r in results if isinstance(r, int)]
    return sum(valid_results)

async def main():
    pool = await get_db_pool()
    batch_loader = BulkBatchLoader(pool)
    
    try:
        logger.info("=" * 60)
        logger.info("ФИЛТЕР 1: Откривање на Симболи")
        logger.info("=" * 60)
        
        sf = SymbolFilter()
        symbols_df = await sf.fetch_and_filter_symbols(pool, settings.max_symbols)
        
        if symbols_df.is_empty():
            logger.error("(X) Не се откриени симболи, исклучување")
            return 0
        
        unique_symbols = symbols_df['symbol'].unique().to_list()
        logger.info(f"(V) Најдени {len(unique_symbols)} симболи за процесирање")
        
        # Insert symbols into Cryptocurrencies table
        async with pool.acquire() as conn:
            async with conn.transaction():
                inserted = 0
                for sym in unique_symbols:
                    try:
                        result = await conn.execute("""
                            INSERT INTO Cryptocurrencies (Symbol)
                            VALUES ($1)
                            ON CONFLICT (Symbol) DO NOTHING
                        """, sym)
        
                        if result == "INSERT 0 1":
                            inserted += 1
        
                    except Exception as e:
                        logger.error(f"(X) Грешка при внесување на симбол '{sym}': {e}")
        
        logger.info(f"(DB) Внесени {inserted} нови симболи во Cryptocurrencies")
        
        logger.info("=" * 60)
        logger.info("ФИЛТРИ 2-5: Pipeline на Процесирање на Податоци")
        logger.info("=" * 60)
        
        batch_size = settings.batch_size
        semaphore = asyncio.Semaphore(settings.max_workers)
        
        stats = {'success': 0, 'failed': 0, 'empty': 0, 'skipped': 0}
        total_rows = 0
        
        for i in range(0, len(unique_symbols), batch_size):
            batch = unique_symbols[i:i + batch_size]
            logger.info(f"\n([]) Процесирање на batch {i//batch_size + 1}: {len(batch)} симболи")
            
            batch_rows = await process_batch_bulk(pool, batch, semaphore, stats)
            total_rows += batch_rows
        
        logger.info("=" * 60)
        logger.info("PIPELINE-ОТ ЗАВРШИ")
        logger.info("=" * 60)
        logger.info(f"(::) Статистика:")
        logger.info(f"  (V) Успешни: {stats['success']}")
        logger.info(f"  (X) Неуспешни: {stats['failed']}")
        logger.info(f"  (!) Празни: {stats['empty']}")
        logger.info(f"  (>>) Прескокнати: {stats['skipped']}")
        logger.info(f"  (S) Вкупно записи: {total_rows:,}")
        
        return total_rows
        
    finally:
        await pool.close()

async def process_batch_bulk(pool, symbols: list, semaphore, stats: dict):
    """
    Асинхрона верзија со голема конкурентност:
    - За секој симбол: се пресметува start/end (DateRangeChecker)
    - Се извршуваат многу корутини (ограничени со семафор) за превземање & трансформација
    - Се собираат Polars DataFrame-и и се извршува едно единствено масовно (bulk) полнење (COPY) за секој batch
    """
    checker = DateRangeChecker(pool)
    transformer = DataTransformer()
    batch_loader = BulkBatchLoader(pool)

    async def fetch_and_transform(symbol: str):
        """
        Враќа Polars DataFrame или None.
        Ова се извршува со семафор (ограничување на конкурентноста) за да се спречат многу симултани превземања.
        """
        try:
            start_date, end_date = await checker.get_data_gap(symbol)
            if start_date >= end_date:
                stats['skipped'] += 1
                logger.debug(f"(>>) {symbol}: ажуриран")
                return None

            downloader = OHLCVDownloader()
            candles = await downloader.fetch_range(symbol, start_date, end_date)

            if not candles:
                stats['empty'] += 1
                logger.warning(f"(!) {symbol}: не се вратени податоци")
                return None

            df = transformer.transform(candles, symbol)
            if df.is_empty():
                stats['empty'] += 1
                logger.warning(f"(!) {symbol}: празно по трансформирањето")
                return None

            return df

        except Exception as e:
            stats['failed'] += 1
            logger.error(f"(X) {symbol}: грешка во превземање/трансформација - {str(e)[:120]}")
            return None

    async def bounded_task(symbol):
        async with semaphore:
            return await fetch_and_transform(symbol)

    tasks = [bounded_task(s) for s in symbols]
    results = await asyncio.gather(*tasks, return_exceptions=False)

    dataframes = [r for r in results if r is not None and hasattr(r, "shape")]

    if not dataframes:
        logger.info("(>>) Не се создадени dataframe-и со овој batch")
        return 0

    rows_loaded = await batch_loader.load_multiple_dataframes(dataframes)

    if rows_loaded and rows_loaded > 0:
        stats['success'] += len(dataframes)
        logger.info(f"(V) Batch-от вчита {rows_loaded} редици од вкупно {len(dataframes)} симболи")
        return rows_loaded
    else:
        stats['failed'] += len(dataframes)
        logger.error(f"(X) Неуспешно полнење на batch-от во базата со податоци")
        return 0


if __name__ == "__main__":
    asyncio.run(main())