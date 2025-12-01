import asyncpg
from datetime import datetime, timedelta
import logging

logger = logging.getLogger(__name__)

class DateRangeChecker:
    def __init__(self, db_pool: asyncpg.Pool):
        self.db = db_pool

    async def get_last_date(self, symbol: str) -> datetime:
        """
        Го зема последниот датум за симболот. Ако не постои датумот, врати 2014-01-01
        """
        query = """
            SELECT MAX(cp.Timestamp) 
            FROM CryptocurrencyPrices cp
            JOIN Cryptocurrencies c ON c.Id = cp.CryptocurrencyId
            WHERE c.Symbol = $1
        """
        result = await self.db.fetchval(query, symbol)
        
        default_start = datetime(2014, 1, 1)
        
        if result:
            logger.info(f"{symbol}: Најдени веќе-постоечки податоци до {result.date()}")
            return result
        else:
            logger.info(f"{symbol}: Нема веќе-постоечки податоци; почнува од {default_start.date()}")
            return default_start

    async def symbol_exists(self, symbol: str) -> bool:
        """Проверува дали симболот има било какви податоци во базата со податоци"""
        query = """
            SELECT EXISTS(
                SELECT 1 
                FROM CryptocurrencyPrices cp
                JOIN Cryptocurrencies c ON c.Id = cp.CryptocurrencyId
                WHERE c.Symbol = $1
            )
        """
        return await self.db.fetchval(query, symbol)

    async def get_data_gap(self, symbol: str) -> tuple[datetime, datetime]:
        """
        Земи го временскиот опсег кој треба да биде пополнет
        Враќа: (датум_почеток, датум_крај)
        """
        last_date = await self.get_last_date(symbol)
        end_date = datetime.utcnow().replace(hour=0, minute=0, second=0, microsecond=0) - timedelta(days=1)
        
        return last_date, end_date