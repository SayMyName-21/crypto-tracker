import ccxt
import polars as pl
import logging
import time
import asyncio
from src.utils.config import settings

logger = logging.getLogger(__name__)

class SymbolFilter:
    def __init__(self, exchange_id: str = None):
        self.exchange_id = exchange_id or settings.exchange_id
        self.exchange = getattr(ccxt, self.exchange_id)()
        self.exchange.load_markets()

    def _test_symbol(self, market):
        """
        Проверува дали одреден симбол враќа вистински OHLCV податоци со 7 дена историја
        """
        try:
            candles = self.exchange.fetch_ohlcv(market['symbol'], '1d', limit=7)
            
            if not candles or len(candles) < 3:
                logger.warning(f"Симбол {market['symbol']} - недоволно податоци: {len(candles)} свеќички")
                return False
                
            last_candle_time = candles[-1][0] / 1000
            days_old = (time.time() - last_candle_time) / 86400
            
            if days_old > 30:
                logger.warning(f"Симбол {market['symbol']} - застарени податоци: последна свеќичка пред {days_old:.1f} дена")
                return False
                
            logger.info(f"(V) Валидиран {market['symbol']}: {len(candles)} свеќички, последните {days_old:.1f} дена")
            return True
            
        except Exception as e:
            logger.warning(f"Симбол {market['symbol']} - неуспешна валидација: {e}")
            return False

    def fetch_and_filter_symbols(self, limit: int = 1000):
        """
        Ги превзема најактивните симболи според volume валидирајќи ги еден по еденF
        """
        try:
            logger.info(f"Превземање на пазари од {self.exchange_id}...")
            markets = self.exchange.load_markets()
            
            usdt_markets = [
                m for m in markets.values()
                if m['quote'] == 'USDT' and m['active'] and m['type'] == 'spot' and m.get('symbol')
            ]
            
            logger.info(f"Најдени {len(usdt_markets)} USDT пазари. Сортирање по volume...")
            
            sorted_markets = sorted(
                usdt_markets,
                key=lambda m: m.get('quoteVolume', 0),
                reverse=True
            )
            
            valid_markets = []
            test_count = min(limit * 2, len(sorted_markets))
            
            logger.info(f"Тестирање на {test_count} најактивни пазари за валидност...")
            
            for i, market in enumerate(sorted_markets[:test_count]):
                if (i + 1) % 25 == 0:
                    logger.info(f"  Тестирање {i+1}/{test_count}: {market['symbol']}")
                
                if self._test_symbol(market):
                    valid_markets.append(market)
                    if len(valid_markets) >= limit:
                        break
                        
                time.sleep(0.1)
            
            logger.info(f"(V) Најдени {len(valid_markets)} валидни симболи од вкупно {test_count} тестирани")
            
            df = pl.DataFrame([
                {
                    "symbol": m['symbol'],
                    "base": m['base'],
                    "quote": m['quote'],
                    "volume": m.get('quoteVolume', 0),
                    "active": m['active']
                }
                for m in valid_markets
            ])
            
            return self.exclude_invalid(df)
            
        except Exception as e:
            logger.error(f"Неуспешно превземање симболи од {self.exchange_id}: {e}")
            return pl.DataFrame()

    def exclude_invalid(self, df: pl.DataFrame):
        """Исклучува stablecoins и wrapped токени"""
        stablecoins = {"USDT", "USDC", "BUSD", "TUSD", "DAI", "USDD", "USDE", "FRAX", "USDP", "PYUSD"}
        wrapped = {"WETH", "WBTC", "WBNB", "STETH", "WBETH"}
        
        filtered = df.filter(
            ~pl.col("base").is_in(stablecoins) & 
            ~pl.col("base").is_in(wrapped)
        )
        
        logger.info(f"Исклучени {len(df) - len(filtered)} stablecoins/wrapped токени")
        return filtered