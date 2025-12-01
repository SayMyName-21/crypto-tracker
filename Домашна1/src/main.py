import asyncio
import argparse
from src.orchestrator import main as run_pipeline
from src.benchmark import timer
from src.utils.config import settings
from src.utils.database import get_db_pool
import logging

logging.basicConfig(
    level=logging.INFO,
    format='%(asctime)s - %(levelname)s - %(message)s'
)

logger = logging.getLogger(__name__)

async def main():
    parser = argparse.ArgumentParser(
        description="Cryptocurrency Data Pipeline - Homework 1",
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog="""
        Примери:
        # Извршување за 100 симболи
        python -m src.main --max-symbols 100
  
        # Извршување за 1000 симболи со празна база на податоци
        python -m src.main --max-symbols 1000 --truncate-db
  
        # Режим на benchmark
        python -m src.benchmark --truncate-db
        """
    )
    
    parser.add_argument(
        "--max-symbols", 
        type=int, 
        default=settings.max_symbols,
        help=f"Максимум симболи за процесирање (стандардно: {settings.max_symbols})"
    )
    parser.add_argument(
        "--truncate-db", 
        action="store_true",
        help="Кастрење на CryptocurrencyPrices табелата пред извршување на benchmark"
    )
    parser.add_argument(
        "--log-level",
        choices=['DEBUG', 'INFO', 'WARNING', 'ERROR'],
        default='INFO',
        help="Подесување на ниво на логирање"
    )
    
    args = parser.parse_args()
    
    settings.max_symbols = args.max_symbols
    logging.getLogger().setLevel(args.log_level)
    
    logger.info("=" * 60)
    logger.info("ЗАПОЧНУВА PIPELINE-ОТ ЗА КРИПТО ПОДАТОЦИ")
    logger.info("=" * 60)
    logger.info(f"Берза: {settings.exchange_id}")
    logger.info(f"Максимум симболи: {settings.max_symbols}")
    logger.info(f"Максимум нишки: {settings.max_workers}")
    logger.info(f"Batch големина: {settings.batch_size}")
    
    if args.truncate_db:
        logger.warning("Кастрење на базата на податоци...")
        pool = await get_db_pool()
        async with pool.acquire() as conn:
            # Truncate prices table first (due to foreign key)
            await conn.execute("TRUNCATE TABLE CryptocurrencyPrices;")
            # Optionally truncate cryptocurrencies table as well
            await conn.execute("TRUNCATE TABLE Cryptocurrencies CASCADE;")
        logger.info("(V) Базата на податоци се скастрена")
        await pool.close()
    
    with timer("Извршување на Целиот Pipeline"):
        total_rows = await run_pipeline()
    
    logger.info("=" * 60)
    logger.info("PIPELINE-ОТ ЗАВРШИ УСПЕШНО")
    logger.info("=" * 60)
    logger.info(f"(S) Вкупно редици во базата со податоци: {total_rows:,}")
    
    return total_rows

if __name__ == "__main__":
    asyncio.run(main())